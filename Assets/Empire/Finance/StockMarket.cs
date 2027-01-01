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
        public const float MinIpoReputation = 35f;
        private const int SharesIssued = 100000;
        private const decimal Commission = 0.005m;

        private static readonly HashSet<string> PublicPlayerCompanies = new();
        private static readonly Dictionary<string, List<decimal>> History = new();

        public static bool IsPublic(Company c)
        {
            if (c == null || string.IsNullOrEmpty(c.Id.Value)) return false;
            if (!c.IsPlayerControlled) return true;
            return PublicPlayerCompanies.Contains(c.Id.Value);
        }

        public static bool CanIpo(Company c)
        {
            if (c == null || !c.IsPlayerControlled || IsPublic(c)) return false;
            if (c.Status == CompanyStatus.Bankrupt || c.Status == CompanyStatus.Closed || c.Status == CompanyStatus.Acquired) return false;
            decimal equity = (decimal)c.Ledger.TotalAssets().Cents - c.Ledger.TotalLiabilities().Cents;
            return equity > 0 && c.Reputation >= MinIpoReputation;
        }

        public static string LaunchIpo(Company c, DateTime date)
        {
            if (c == null) return "Empresa inválida.";
            if (IsPublic(c)) return $"{c.Name} já está listada na Bolsa.";
            decimal equityCents = (decimal)c.Ledger.TotalAssets().Cents - c.Ledger.TotalLiabilities().Cents;
            if (equityCents <= 0) return "Patrimônio líquido positivo necessário para IPO.";
            if (c.Reputation < MinIpoReputation)
                return $"Reputação mínima para IPO: {MinIpoReputation:0} (atual: {c.Reputation:0}).";

            PublicPlayerCompanies.Add(c.Id.Value);
            // Oferta primária: capta 20% do patrimônio líquido para o caixa da empresa.
            long raisedCents = (long)Math.Round(equityCents * 0.20m, MidpointRounding.AwayFromZero);
            if (raisedCents > 0)
            {
                Money raised = Money.FromCents(raisedCents);
                c.Ledger.Post(date, $"IPO na Bolsa de Valores: {c.Name}", "IPO-" + c.Id.Value,
                    new LedgerEntryLine("1000", raised, Money.Zero, "Caixa"),
                    new LedgerEntryLine("3000", Money.Zero, raised, "Capital social"));
                c.CashOnHand = c.Ledger.GetBalance("1000");
            }
            RecordMonth(c);
            return $"IPO concluído! {c.Name} estreou na Bolsa (+{Money.FromCents(raisedCents).ToRawString()} no caixa).";
        }

        // Mercado secundário. Uma ordem pessoal nunca altera o balanço do emissor.
        public static Money Quote(Company c)
        {
            if (c == null || string.IsNullOrEmpty(c.Id.Value) ||
                c.Status == CompanyStatus.Bankrupt || c.Status == CompanyStatus.Closed ||
                c.Status == CompanyStatus.Acquired) return Money.Zero;
            if (c.IsPlayerControlled && !IsPublic(c)) return Money.Zero;

            decimal equity = (decimal)c.Ledger.TotalAssets().Cents - c.Ledger.TotalLiabilities().Cents;
            if (equity <= 0) return Money.Zero;
            // Limita o impacto de um único mês excepcional a metade do patrimônio.
            decimal earnings = ((decimal)c.MonthlyRevenue.Cents - c.MonthlyExpenses.Cents) * 6m;
            decimal premium = Math.Max(-equity / 2, Math.Min(equity / 2, earnings));
            decimal risk = (decimal)Math.Clamp(c.Risk.BankruptcyRisk, 0f, 100f);
            decimal valuation = (equity + premium) * (1m - risk / 125m);
            return Money.FromCents((long)Math.Round(valuation / SharesIssued, MidpointRounding.AwayFromZero));
        }

        public static Money MarketCap(Company c) => Money.FromCents(Quote(c).Cents * SharesIssued);

        public static void RecordMonth(Company c)
        {
            if (!IsPublic(c)) return;
            decimal price = Quote(c).ToUnits();
            if (price <= 0) return;
            if (!History.TryGetValue(c.Id.Value, out var list))
            {
                list = new List<decimal>(12);
                History[c.Id.Value] = list;
            }
            list.Add(price);
            while (list.Count > 12) list.RemoveAt(0);
        }

        public static decimal[] GetHistory12M(Company c)
        {
            decimal current = Quote(c).ToUnits();
            if (c == null || current <= 0) return Array.Empty<decimal>();

            if (!History.TryGetValue(c.Id.Value, out var recorded))
                recorded = new List<decimal>();

            var result = new decimal[12];
            int keep = Math.Min(12, recorded.Count);
            int pad = 12 - keep;

            // Preenche meses anteriores ao início da simulação com curva histórica suave determinística.
            int seed = c.Id.Value.GetHashCode();
            decimal anchor = keep > 0 ? recorded[0] : current;
            for (int i = 0; i < pad; i++)
            {
                float t = (float)(pad - i) / Math.Max(1, pad);
                float wave = (float)Math.Sin((i + (seed & 15)) * 0.9f) * 0.045f;
                float drift = -0.06f * t;
                result[i] = Math.Max(0.10m, Math.Round(anchor * (decimal)(1f + drift + wave), 2));
            }
            for (int i = 0; i < keep; i++)
                result[pad + i] = recorded[recorded.Count - keep + i];
            result[11] = current;
            return result;
        }

        public static float Change12MPercent(Company c)
        {
            var h = GetHistory12M(c);
            if (h.Length < 2 || h[0] <= 0) return 0f;
            return (float)((h[h.Length - 1] - h[0]) / h[0] * 100m);
        }

        public static string TickerCode(Company c)
        {
            if (c == null || string.IsNullOrWhiteSpace(c.Name)) return "EMPR";
            string letters = "";
            foreach (char ch in c.Name.ToUpperInvariant())
                if (char.IsLetter(ch)) { letters += ch; if (letters.Length == 4) break; }
            if (letters.Length < 3) letters = letters.PadRight(4, 'X');
            return letters + (c.IsPlayerControlled ? "3" : "4");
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
            if (career == null || c == null)
                return "Escolha uma empresa listada.";
            if (c.IsPlayerControlled && !IsPublic(c))
                return "Faça IPO para negociar esta empresa na Bolsa.";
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
            return $"{action} de {Math.Abs(quantity)} {TickerCode(c)} por {Money.FromCents((long)Math.Abs(payment)).ToRawString()} (taxa inclusa).";
        }
    }
}
