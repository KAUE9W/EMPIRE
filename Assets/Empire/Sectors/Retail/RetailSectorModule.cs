using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.Retail
{
    public sealed class RetailSectorModule : ISectorModule
    {
        private readonly SectorDescriptor _descriptor;
        private readonly List<InvestmentDefinition> _investments;
        private readonly List<JobRoleDefinition> _roles;
        private readonly List<ProductAttributeDefinition> _productAttributes;

        public RetailSectorModule()
        {
            _descriptor = new SectorDescriptor
            {
                Id = SectorId.Retail,
                Name = "Varejo",
                Description = "Varejo físico/digital: catálogo, preço, logística e experiência do cliente. Compete por sortimento, margem e eficiência.",
                SuggestedMinCapital = Money.FromUnits(200000m),
                SuggestedMaxCapital = Money.FromUnits(20000000m),
                KeyRisks = new[] { "Ruptura de estoque", "Margem baixa", "Logística cara", "Concorrência de preço" },
                KeyOpportunities = new[] { "Escala", "Marca própria", "Omnichannel", "Fidelização" }
            };

            _productAttributes = new List<ProductAttributeDefinition>
            {
                Attr("assortment", "Sortimento", 0, 100, 35, "product"),
                Attr("pricing", "Competitividade de preço", 0, 100, 40, "market"),
                Attr("logistics", "Logística", 0, 100, 30, "operations"),
                Attr("customer_experience", "Experiência do cliente", 0, 100, 30, "service"),
                Attr("digital_presence", "Presença digital", 0, 100, 25, "digital"),
                Attr("supply_chain", "Cadeia de suprimentos", 0, 100, 30, "operations"),
                Attr("brand", "Marca", 0, 100, 20, "market"),
                Attr("store_quality", "Qualidade da loja", 0, 100, 30, "operations")
            };

            _investments = new List<InvestmentDefinition>
            {
                Inv("rt_logistics", "Logística e entrega", "operations", 20000m, 1500000m, 15, 75, new[]{"rt_logistics_manager"}, "Entrega melhor", 0.2f, new[]{"logistics","customer_experience"}, "Reduz prazo e falhas de entrega."),
                Inv("rt_ecommerce", "E-commerce e app", "engineering", 15000m, 900000m, 14, 60, new[]{"rt_ecom_engineer"}, "Canal digital", 0.15f, new[]{"digital_presence","customer_experience"}, "Melhora loja online e conversão."),
                Inv("rt_supply", "Cadeia de suprimentos", "operations", 20000m, 1200000m, 20, 90, new[]{"rt_supply_analyst"}, "Menos ruptura", 0.2f, new[]{"supply_chain","assortment"}, "Reduz ruptura e melhora reposição."),
                Inv("rt_brand", "Marca e campanhas", "marketing", 10000m, 800000m, 7, 45, new[]{"rt_marketing"}, "Marca forte", 0.1f, new[]{"brand","pricing"}, "Aumenta demanda e percepção."),
                Inv("rt_store", "Melhoria de loja", "operations", 15000m, 1000000m, 14, 60, new[]{"rt_store_manager"}, "Loja melhor", 0.1f, new[]{"store_quality","customer_experience"}, "Melhora layout e atendimento."),
                Inv("rt_quality", "Qualidade e pós-venda", "quality", 8000m, 400000m, 7, 30, new[]{"rt_quality"}, "Menos reclamações", 0.05f, new[]{"customer_experience","brand"}, "Melhora pós-venda e confiança."),
                Inv("rt_cold", "Refrigeração de perecíveis", "operations", 22000m, 264000m, 14, 42, new[]{"rt_butcher"}, "Refrigeração de perecíveis", 0.14f, new[]{"store_quality","assortment"}, "Mantém a qualidade dos cortes na exposição."),
                Inv("rt_shelves", "Organização de prateleiras", "operations", 5000m, 60000m, 7, 21, new[]{"rt_restock"}, "Organização de prateleiras", 0.08f, new[]{"customer_experience","assortment"}, "Facilita encontrar produtos e repor faltas."),
                Inv("rt_checkout", "Caixas automáticos", "operations", 18000m, 216000m, 12, 36, new[]{"rt_cashier"}, "Caixas automáticos", 0.15f, new[]{"customer_experience","store_quality"}, "Abre filas rápidas para cestas pequenas."),
                Inv("rt_waste", "Controle de validade", "operations", 7000m, 84000m, 9, 27, new[]{"rt_stock"}, "Controle de validade", 0.1f, new[]{"supply_chain","pricing"}, "Prioriza lotes com vencimento próximo."),
                Inv("rt_private", "Marcas próprias", "operations", 25000m, 300000m, 21, 63, new[]{"rt_buyer"}, "Marcas próprias", 0.22f, new[]{"brand","assortment"}, "Negocia produtos exclusivos com fornecedores."),
                Inv("rt_bakery", "Padaria local", "operations", 15000m, 180000m, 13, 39, new[]{"rt_baker"}, "Padaria local", 0.14f, new[]{"assortment","customer_experience"}, "Oferece fornadas ao longo do dia."),
                Inv("rt_hygiene", "Higiene da loja", "operations", 4000m, 48000m, 7, 21, new[]{"rt_clean"}, "Higiene da loja", 0.07f, new[]{"store_quality","brand"}, "Reforça a rotina de limpeza nas áreas de manipulação."),
                Inv("rt_promos", "Promoções locais", "marketing", 6000m, 72000m, 7, 21, new[]{"rt_analyst"}, "Promoções locais", 0.12f, new[]{"pricing","brand"}, "Escolhe ofertas por demanda do bairro."),
                Inv("rt_expansion", "Abertura de filial", "operations", 95000m, 1140000m, 42, 126, new[]{"rt_store_manager"}, "Abertura de filial", 0.27f, new[]{"logistics","brand"}, "Amplia a presença regional da rede.")
            };

            _roles = new List<JobRoleDefinition>
            {
                Role("rt_store_manager", "Gerente de Loja", "operations", 3500m, 12000m, new[]{"retail","management"}, 3),
                Role("rt_logistics_manager", "Gestor de Logística", "operations", 5000m, 18000m, new[]{"logistics","supply"}, 3),
                Role("rt_supply_analyst", "Analista de Suprimentos", "operations", 4000m, 14000m, new[]{"supply","planning"}, 2),
                Role("rt_ecom_engineer", "Engenheiro E-commerce", "engineering", 6000m, 20000m, new[]{"web","ecommerce"}, 3),
                Role("rt_marketing", "Marketing de Varejo", "marketing", 3500m, 12000m, new[]{"marketing","growth"}, 2),
                Role("rt_quality", "Analista de Qualidade", "quality", 3000m, 10000m, new[]{"qa","service"}, 2),
                Role("rt_cashier", "Operador de caixa", "operations", 1800m, 5400m, new[]{"service","pos"}, 1),
                Role("rt_restock", "Repositor", "operations", 1900m, 5700m, new[]{"shelves","stock"}, 1),
                Role("rt_buyer", "Comprador", "operations", 3700m, 11100m, new[]{"sourcing","pricing"}, 2),
                Role("rt_stock", "Estoquista", "operations", 2100m, 6300m, new[]{"inventory","storage"}, 1),
                Role("rt_butcher", "Açougueiro", "operations", 2700m, 8100m, new[]{"meat","cuts"}, 2),
                Role("rt_baker", "Padeiro", "operations", 2500m, 7500m, new[]{"baking","production"}, 2),
                Role("rt_clean", "Auxiliar de limpeza", "operations", 1800m, 5400m, new[]{"cleaning","hygiene"}, 1),
                Role("rt_analyst", "Analista comercial", "marketing", 3900m, 11700m, new[]{"demand","pricing"}, 2)
            };
        }

        public SectorDescriptor Descriptor => _descriptor;
        public IReadOnlyList<InvestmentDefinition> Investments => _investments;
        public IReadOnlyList<JobRoleDefinition> Roles => _roles;
        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes => _productAttributes;

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            var company = new Company(name, SectorId.Retail.ToString(), isPlayerControlled: true, foundedDate);
            company.Country = country; company.City = city;
            company.EnsureDefaultDepartments();
            company.CashOnHand = initialCapital;
            company.Reputation = 20f;
            company.Ledger.Post(foundedDate, "Aporte inicial de capital", "SEED",
                new LedgerEntryLine("1000", initialCapital, Money.Zero, "Caixa"),
                new LedgerEntryLine("3000", Money.Zero, initialCapital, "Capital social"));
            return company;
        }

        private static ProductAttributeDefinition Attr(string id, string name, float min, float max, float def, string category) => new ProductAttributeDefinition { Id=id, Name=name, MinValue=min, MaxValue=max, DefaultValue=def, Category=category };
        private static InvestmentDefinition Inv(string id, string name, string dept, decimal minCost, decimal maxCost, int minDays, int maxDays, string[] roles, string goal, float risk, string[] attrs, string benefit) => new InvestmentDefinition { Id=id, Name=name, DepartmentId=dept, MinCost=Money.FromUnits(minCost), MaxCost=Money.FromUnits(maxCost), MinDays=minDays, MaxDays=maxDays, RequiredRoles=roles, RequiredTechIds=Array.Empty<string>(), Goal=goal, Risk=risk, AffectedAttributes=attrs, ExpectedBenefit=benefit };
        private static JobRoleDefinition Role(string id, string name, string dept, decimal minSal, decimal maxSal, string[] skills, int seniority) => new JobRoleDefinition { Id=id, Name=name, DepartmentId=dept, MinSalary=Money.FromUnits(minSal), MaxSalary=Money.FromUnits(maxSal), CoreSkills=skills, Seniority=seniority };
    }
}
