using System;
using System.Collections.Generic;
using Empire.Companies;
using Empire.Core;
using Empire.Products;
using Empire.Sectors;
using Empire.Employees;
using Empire.Economy;

namespace Empire.AI
{
    /// <summary>
    /// IA concorrente heuristica por setor. Mantem o mercado vivo no slice atual.
    /// </summary>
    public sealed class CompetitorAiSystem
    {
        private readonly Random _rng;

        public CompetitorAiSystem(int seed = 123)
        {
            _rng = new Random(seed);
        }

        public void EnsureDefaultCompetitors(SimulationController sim, DateTime now)
        {
            if (sim == null) return;
            EnsureSectorCompetitor(sim, now, SectorId.ArtificialIntelligence, "NovaMind AI", "Brasil", "Curitiba", Money.FromUnits(800000m),
                "NovaMind Chat", "1.0", 39m);
            EnsureSectorCompetitor(sim, now, SectorId.Automotive, "Atlas Motors", "Brasil", "Joinville", Money.FromUnits(3500000m),
                "Atlas Sedan", "1.0", 85000m);
            EnsureSectorCompetitor(sim, now, SectorId.Smartphone, "Arco Mobile", "Brasil", "Manaus", Money.FromUnits(1800000m),
                "Arco S1", "1.0", 2399m);
            EnsureSectorCompetitor(sim, now, SectorId.GameDevelopment, "Vento Sul Games", "Brasil", "Porto Alegre", Money.FromUnits(650000m),
                "Ilhas do Vento", "1.0", 109m);
            EnsureSectorCompetitor(sim, now, SectorId.Semiconductor, "Nexo Silicon", "Brasil", "Campinas", Money.FromUnits(6000000m),
                "Nexo NX1", "1.0", 2450m);
            EnsureSectorCompetitor(sim, now, SectorId.Banking, "Banco Farol", "Brasil", "Recife", Money.FromUnits(2500000m),
                "Conta Farol", "1.0", 29m);
            EnsureSectorCompetitor(sim, now, SectorId.Retail, "Rede Pomar", "Brasil", "Salvador", Money.FromUnits(900000m),
                "Cesta Pomar", "1.0", 48m);
        }

        private void EnsureSectorCompetitor(SimulationController sim, DateTime now, SectorId sectorId, string name, string country, string city, Money capital, string productName, string version, decimal price)
        {
            for (int i = 0; i < sim.Companies.Count; i++)
            {
                Company c = sim.Companies[i];
                if (!c.IsPlayerControlled && c.SectorId == sectorId.ToString()) return;
            }

            if (!sim.Sectors.TryGet(sectorId, out _)) return;
            Company rival = sim.CreateCompetitorCompany(sectorId, name, country, city, now, capital);
            ProductInstance p = sim.CreateAndLaunchProduct(rival, productName, version, Money.FromUnits(price), now);

            ISectorModule module = sim.GetSectorModule(rival.SectorId);
            if (module != null)
            {
                if (module.Roles.Count > 0)
                {
                    JobRoleDefinition r0 = module.Roles[0];
                    sim.HireEmployee(rival, r0.Id, r0.DepartmentId, "Rival " + r0.Name, SeniorityLevel.Senior);
                }
                if (module.Roles.Count > 1)
                {
                    JobRoleDefinition r1 = module.Roles[1];
                    sim.HireEmployee(rival, r1.Id, r1.DepartmentId, "Rival " + r1.Name, SeniorityLevel.Pleno);
                }

                InvestmentDefinition inv = PickInvestment(module, p);
                if (inv != null)
                {
                    try { sim.QueueInvestmentByDefinitionId(rival, p, inv.Id, SuggestBudget(inv), SuggestDeadline(inv)); }
                    catch { /* ignore */ }
                }
            }
        }

        public void ProcessMonth(SimulationController sim, NewsFeed news, DateTime? date = null)
        {
            if (sim == null) return;
            DateTime now = date ?? DateTime.UtcNow;
            for (int i = 0; i < sim.Companies.Count; i++)
            {
                Company c = sim.Companies[i];
                if (c.IsPlayerControlled) continue;
                if (c.Status == CompanyStatus.Bankrupt || c.Status == CompanyStatus.Closed) continue;

                List<ProductInstance> products = sim.GetProductsForCompany(c.Id);
                AdjustPrices(c, products);
                MaybeInvest(sim, c, products, news, now);
                MaintainStaff(sim, c);
            }
        }

        private void AdjustPrices(Company company, List<ProductInstance> products)
        {
            for (int p = 0; p < products.Count; p++)
            {
                ProductInstance product = products[p];
                if (product.Status != ProductStatus.Launched) continue;

                float factor = 1.0f;
                if (company.CashOnHand.Cents < 0) factor = 1.03f;
                else if (product.MarketFitScore < 35f) factor = 0.95f;
                else if (product.MarketFitScore > 70f) factor = 1.02f;
                else factor = 1.0f + ((float)(_rng.NextDouble() * 0.06 - 0.03));

                long refCents = (long)(MarketSimulator.GetReferencePrice(product.SectorId) * 100f);
                long min = Math.Max(100, refCents / 4);
                long max = Math.Max(min + 100, refCents * 4);
                long newCents = Math.Max(min, Math.Min(max, (long)(product.UnitPrice.Cents * factor)));
                product.UnitPrice = Money.FromCents(newCents);
            }
        }

        private void MaybeInvest(SimulationController sim, Company company, List<ProductInstance> products, NewsFeed news, DateTime now)
        {
            Money cash = company.Ledger.GetBalance("1000");
            long minCashCents = (long)(MarketSimulator.GetMinMonthlyOps(company.SectorId) * 200m); // 2x min ops
            if (cash.Cents < Math.Max(3000000L, minCashCents)) return;
            if (products.Count == 0) return;

            ISectorModule module = sim.GetSectorModule(company.SectorId);
            if (module == null || module.Investments.Count == 0) return;

            // avoid over-queueing
            int active = 0;
            List<InvestmentOrder> orders = sim.GetInvestmentsForCompany(company.Id);
            for (int i = 0; i < orders.Count; i++)
            {
                if (orders[i].Status == InvestmentOrderStatus.InProgress || orders[i].Status == InvestmentOrderStatus.Pending) active++;
            }
            if (active >= 2) return;

            ProductInstance target = products[_rng.Next(products.Count)];
            InvestmentDefinition inv = PickInvestment(module, target);
            if (inv == null) return;

            Money budget = SuggestBudget(inv);
            if (cash.Cents < budget.Cents * 2) budget = Money.FromCents(Math.Max(inv.MinCost.Cents, cash.Cents / 3));
            int deadline = SuggestDeadline(inv);
            try
            {
                sim.QueueInvestmentByDefinitionId(company, target, inv.Id, budget, deadline);
                news?.Add(now, "concorrente", "Concorrente investiu", $"{company.Name} iniciou {inv.Name} em {target.Name}.", company.Id.Value);
            }
            catch { }
        }

        private void MaintainStaff(SimulationController sim, Company company)
        {
            int staffCap = company.SectorId switch
            {
                "Automotive" => 12,
                "Semiconductor" => 12,
                "Semiconductors" => 12,
                "Smartphone" => 8,
                "Banking" => 8,
                _ => 6
            };
            int staff = sim.CountEmployees(company.Id);
            if (staff >= staffCap) return;
            Money cash = company.Ledger.GetBalance("1000");
            long minCashCents = (long)(MarketSimulator.GetMinMonthlyOps(company.SectorId) * 300m); // 3x min ops
            if (cash.Cents < Math.Max(5000000L, minCashCents)) return;
            ISectorModule module = sim.GetSectorModule(company.SectorId);
            if (module == null || module.Roles.Count == 0) return;
            JobRoleDefinition role = module.Roles[_rng.Next(module.Roles.Count)];
            sim.HireEmployee(company, role.Id, role.DepartmentId, null, SeniorityLevel.Pleno);
        }

        private InvestmentDefinition PickInvestment(ISectorModule module, ProductInstance product)
        {
            if (module == null || module.Investments.Count == 0) return null;

            // Prefer investments affecting a weak attribute.
            List<InvestmentDefinition> candidates = new List<InvestmentDefinition>();
            float weakestValue = 999f;
            string weakestAttr = null;
            if (product != null)
            {
                for (int i = 0; i < product.Attributes.Count; i++)
                {
                    if (product.Attributes[i].Value < weakestValue)
                    {
                        weakestValue = product.Attributes[i].Value;
                        weakestAttr = product.Attributes[i].AttributeId;
                    }
                }
            }

            if (!string.IsNullOrEmpty(weakestAttr))
            {
                for (int i = 0; i < module.Investments.Count; i++)
                {
                    InvestmentDefinition inv = module.Investments[i];
                    if (inv.AffectedAttributes == null) continue;
                    for (int a = 0; a < inv.AffectedAttributes.Length; a++)
                    {
                        if (inv.AffectedAttributes[a] == weakestAttr) { candidates.Add(inv); break; }
                    }
                }
            }

            if (candidates.Count > 0) return candidates[_rng.Next(candidates.Count)];
            return module.Investments[_rng.Next(module.Investments.Count)];
        }

        private static Money SuggestBudget(InvestmentDefinition def)
        {
            long min = def.MinCost.Cents;
            long max = def.MaxCost.Cents;
            long suggested = min + (long)((max - min) * 0.15);
            long cap = Money.FromUnits(300000m).Cents;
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
    }
}
