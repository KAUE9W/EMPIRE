using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Finance;
using Empire.Products;
using Empire.Companies;

namespace Empire.Economy
{
    /// <summary>
    /// Simulador de mercado agregado (sem GameObject por consumidor).
    /// Demanda depende de preço, qualidade, reputação, adequação, condição econômica e concorrência no setor.
    /// </summary>
    public sealed class MarketSimulator
    {
        public float GlobalDemandIndex = 1.0f; // 1 = normal
        public float InflationRateAnnual = 0.04f;
        public float BaseInterestRate = 0.10f;

        private readonly Random _rng;

        public MarketSimulator(int seed = 12345)
        {
            _rng = new Random(seed);
        }

        public void ProcessMonth(DateTime date, IReadOnlyList<Company> companies, IReadOnlyList<ProductInstance> products, DomainEventBus bus)
        {
            // Indexador simples de economia (ciclo leve).
            float cycle = (float)Math.Sin((date.Year * 12 + date.Month) * 0.15f) * 0.05f;
            GlobalDemandIndex = Clamp(0.6f, 1.4f, 1.0f + cycle);

            // Agrupa produtos lançados por setor para dividir a demanda entre produtos do jogador e rivais.
            var bySector = new Dictionary<string, List<(ProductInstance product, Company company, float weight, float valuePerception, float noise)>>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < products.Count; i++)
            {
                ProductInstance product = products[i];
                if (product.Status != ProductStatus.Launched) continue;

                Company company = FindCompany(companies, product.CompanyId);
                if (company == null) continue;
                if (company.Status == CompanyStatus.Bankrupt || company.Status == CompanyStatus.Closed) continue;

                string sector = NormalizeSector(product.SectorId);
                if (!bySector.TryGetValue(sector, out var list))
                {
                    list = new List<(ProductInstance, Company, float, float, float)>();
                    bySector[sector] = list;
                }

                float valuePerception = ComputeValuePerception(product, company);
                float demandWeight = ComputeRawDemand(product, company, valuePerception, date.Month);
                float noise = 0.9f + ((float)_rng.NextDouble() * 0.2f);
                list.Add((product, company, demandWeight, valuePerception, noise));
            }

            foreach (var kv in bySector)
            {
                var list = kv.Value;
                float totalWeight = 0f;
                for (int i = 0; i < list.Count; i++) totalWeight += Math.Max(0f, list[i].weight);

                // Múltiplos produtos/rivais expandem levemente o mercado total, mas dividem clientes.
                float sectorExpansion = 1f + (0.15f * Math.Min(4, list.Count - 1));
                float maxSectorDemand = 0f;
                if (list.Count > 1)
                {
                    float avgPerception = 0f;
                    for (int i = 0; i < list.Count; i++) avgPerception += list[i].valuePerception;
                    avgPerception /= list.Count;
                    maxSectorDemand = GetBaseMonthlyDemand(kv.Key) * GlobalDemandIndex * (0.25f + (avgPerception * 1.75f)) * sectorExpansion;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    var item = list[i];
                    ProductInstance product = item.product;
                    Company company = item.company;

                    float targetDemand = item.weight;
                    if (list.Count > 1 && totalWeight > maxSectorDemand && totalWeight > 0f)
                    {
                        float share = Math.Max(0f, item.weight) / totalWeight;
                        targetDemand = maxSectorDemand * share;
                    }

                    MonthlyResult result = FinalizeProductMonth(product, company, targetDemand, item.valuePerception, item.noise);
                    if (product.Game != null) { product.Game.Months++; product.Game.LastRevenue = result.Revenue.Cents; }
                    product.UnitsSoldLastMonth = result.UnitsSold;
                    product.UnitsSoldTotal += result.UnitsSold;
                    product.MarketFitScore = result.MarketFit;

                    if (result.Revenue.Cents > 0)
                    {
                        company.Ledger.Post(date, $"Receita vendas: {product.Name} {product.Version}", $"SALE-{product.Id.Value}-{date:yyyyMM}",
                            new LedgerEntryLine("1000", result.Revenue, Money.Zero, "Caixa"),
                            new LedgerEntryLine("4000", Money.Zero, result.Revenue, "Receita de vendas"));
                    }

                    if (result.OperatingCost.Cents > 0)
                    {
                        Money cash = company.Ledger.GetBalance("1000");
                        if (cash >= result.OperatingCost)
                        {
                            company.Ledger.Post(date, $"Custo operacional produto: {product.Name}", $"COST-{product.Id.Value}-{date:yyyyMM}",
                                new LedgerEntryLine("5500", result.OperatingCost, Money.Zero, "Despesa operacional"),
                                new LedgerEntryLine("1000", Money.Zero, result.OperatingCost, "Caixa"));
                        }
                        else if (cash.Cents > 0)
                        {
                            Money payable = result.OperatingCost - cash;
                            company.Ledger.Post(date, $"Custo operacional produto (parcial): {product.Name}", $"COST-{product.Id.Value}-{date:yyyyMM}",
                                new LedgerEntryLine("5500", result.OperatingCost, Money.Zero, "Despesa operacional"),
                                new LedgerEntryLine("1000", Money.Zero, cash, "Caixa"),
                                new LedgerEntryLine("2000", Money.Zero, payable, "Contas a pagar"));
                        }
                        else
                        {
                            company.Ledger.Post(date, $"Custo operacional produto (a pagar): {product.Name}", $"COST-{product.Id.Value}-{date:yyyyMM}",
                                new LedgerEntryLine("5500", result.OperatingCost, Money.Zero, "Despesa operacional"),
                                new LedgerEntryLine("2000", Money.Zero, result.OperatingCost, "Contas a pagar"));
                        }
                    }

                    company.MonthlyRevenue += result.Revenue;
                    company.CashOnHand = company.Ledger.GetBalance("1000");
                }
            }
        }

        public MonthlyResult SimulateProductMonth(ProductInstance product, Company company)
        {
            float valuePerception = ComputeValuePerception(product, company);
            float demand = ComputeRawDemand(product, company, valuePerception);
            float noise = 0.9f + ((float)_rng.NextDouble() * 0.2f);
            return FinalizeProductMonth(product, company, demand, valuePerception, noise);
        }

        private static float ComputeValuePerception(ProductInstance product, Company company)
        {
            float quality = Clamp01(product.QualityScore / 100f);
            float reputation = Clamp01(company.Reputation / 100f);
            float price = Math.Max(1f, (float)product.UnitPrice.Cents / 100f);

            float referencePrice = GetReferencePrice(product.SectorId);
            float priceFactor = referencePrice / Math.Max(1f, price);
            priceFactor = (float)Math.Pow(Clamp(0.15f, 2.5f, priceFactor), 0.75f);

            return (quality * 0.55f) + (reputation * 0.25f) + (Clamp01(priceFactor / 2.5f) * 0.20f);
        }

        private float ComputeRawDemand(ProductInstance product, Company company, float valuePerception, int month = 0)
        {
            float price = Math.Max(1f, (float)product.UnitPrice.Cents / 100f);
            float referencePrice = GetReferencePrice(product.SectorId);
            float demand = GetBaseMonthlyDemand(product.SectorId) * GlobalDemandIndex * (0.25f + (valuePerception * 1.75f));

            // Acima do preço de referência, menos clientes conseguem pagar.
            float premium = Math.Max(0f, price / referencePrice - 1f);
            demand *= (float)Math.Exp(-premium);
            if (product.Game != null) demand *= product.Game.Reach(product, month);
            if (product.Ai != null) demand *= product.Ai.ApiRevenueMultiplier();
            if (product.SectorProfile != null) demand *= product.SectorProfile.DemandMultiplier();
            return demand;
        }

        private static MonthlyResult FinalizeProductMonth(ProductInstance product, Company company, float demand, float valuePerception, float noise)
        {
            float quality = Clamp01(product.QualityScore / 100f);
            int units = Math.Max(0, (int)Math.Round(demand * noise));

            // Capacidade operacional: limitada pela equipe real (+ fração pequena do fundador solo).
            int capacity = EstimateCapacity(company, product);
            if (units > capacity) units = capacity;

            long revenueCents = (long)units * product.UnitPrice.Cents;
            if (product.Game != null)
            {
                var g = product.Game;
                if (g.Model == 1) revenueCents = (long)units * (800 + g.Players * 12);
                revenueCents += (long)units * Math.Min(10, g.DLC) * 320;
            }
            Money revenue = Money.FromCents(revenueCents);

            // Custo operacional cresce com usuários/unidades e qualidade.
            float opsPerUnit = GetOpsCostPerUnit(product.SectorId) * (0.7f + (quality * 0.6f));
            if (product.Ai != null) opsPerUnit *= Math.Clamp(0.65f + (product.Ai.CostPer1MTokens / 25f), 0.55f, 1.8f);
            if (product.SectorProfile != null) opsPerUnit *= product.SectorProfile.OpsCostMultiplier();
            Money operatingCost = Money.FromCents((long)Math.Round(units * opsPerUnit * 100f));
            Money minOps = Money.FromUnits(GetMinMonthlyOps(product.SectorId));
            if (operatingCost < minOps) operatingCost = minOps;

            if (product.Game != null)
            {
                if (product.Game.Online) operatingCost += Money.FromUnits(2500m + units * 1.5m);
                if (product.Game.Engine == 1) operatingCost += revenue * .05m;
                if (product.Game.Platform == 1 || product.Game.Platform == 3) operatingCost += revenue * .10m;
            }
            float marketFit = Clamp01(valuePerception) * 100f;
            return new MonthlyResult
            {
                UnitsSold = units,
                Revenue = revenue,
                OperatingCost = operatingCost,
                MarketFit = marketFit
            };
        }

        public static float GetReferencePrice(string sectorId)
        {
            return NormalizeSector(sectorId) switch
            {
                "ArtificialIntelligence" => 60f,   // assinatura mensal
                "Automotive" => 90000f,             // preço de veículo
                "Smartphone" => 2500f,
                "GameDevelopment" => 120f,
                "Semiconductor" => 2500f,
                "Banking" => 30f,
                "Retail" => 50f,
                _ => 100f
            };
        }

        public static float GetBaseMonthlyDemand(string sectorId)
        {
            return NormalizeSector(sectorId) switch
            {
                "ArtificialIntelligence" => 2500f,  // usuários
                "Automotive" => 120f,               // veículos
                "Smartphone" => 1200f,
                "GameDevelopment" => 3000f,
                "Semiconductor" => 400f,
                "Banking" => 2000f,
                "Retail" => 8000f,
                _ => 500f
            };
        }

        public static float GetOpsCostPerUnit(string sectorId)
        {
            return NormalizeSector(sectorId) switch
            {
                "ArtificialIntelligence" => 8f,
                "Automotive" => 65000f,
                "Smartphone" => 1400f,
                "GameDevelopment" => 8f,
                "Semiconductor" => 1300f,
                "Banking" => 4f,
                "Retail" => 28f,
                _ => 10f
            };
        }

        public static decimal GetMinMonthlyOps(string sectorId)
        {
            return NormalizeSector(sectorId) switch
            {
                "ArtificialIntelligence" => 15000m,
                "Automotive" => 200000m,
                "Smartphone" => 80000m,
                "GameDevelopment" => 10000m,
                "Semiconductor" => 150000m,
                "Banking" => 50000m,
                "Retail" => 30000m,
                _ => 10000m
            };
        }

        private static int EstimateCapacity(Company company, ProductInstance product)
        {
            float staff = 0.25f + company.EmployeeIds.Count; // fundador solo = 0.25; cada contratação soma 1.0
            float infra = 0.5f + (Clamp01(company.Reputation / 100f) * 0.5f);
            float baseCap = staff * 500f * infra;

            float sectorMultiplier = NormalizeSector(product.SectorId) switch
            {
                "Automotive" => 0.05f,
                "Semiconductor" => 0.2f,
                "Smartphone" => 0.8f,
                "Retail" => 3f,
                "Banking" => 2f,
                "GameDevelopment" => 2.5f,
                "ArtificialIntelligence" => 4f,
                _ => 1f
            };

            return Math.Max(10, (int)(baseCap * sectorMultiplier));
        }

        private static string NormalizeSector(string sectorId)
        {
            if (string.IsNullOrWhiteSpace(sectorId)) return "";
            if (sectorId == "Semiconductors") return "Semiconductor";
            return sectorId;
        }

        private static Company FindCompany(IReadOnlyList<Company> companies, CompanyId id)
        {
            for (int i = 0; i < companies.Count; i++)
            {
                if (companies[i].Id == id) return companies[i];
            }
            return null;
        }

        private static float Clamp(float min, float max, float value)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static float Clamp01(float value) => Clamp(0f, 1f, value);

        public struct MonthlyResult
        {
            public int UnitsSold;
            public Money Revenue;
            public Money OperatingCost;
            public float MarketFit;
        }
    }
}
