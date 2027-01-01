using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.Banking
{
    public sealed class BankingSectorModule : ISectorModule
    {
        private readonly SectorDescriptor _descriptor;
        private readonly List<InvestmentDefinition> _investments;
        private readonly List<JobRoleDefinition> _roles;
        private readonly List<ProductAttributeDefinition> _productAttributes;

        public BankingSectorModule()
        {
            _descriptor = new SectorDescriptor
            {
                Id = SectorId.Banking,
                Name = "Banco Digital",
                Description = "Banco/fintech: contas, cartões, crédito e app. Compete por confiança, segurança, taxas e experiência digital.",
                SuggestedMinCapital = Money.FromUnits(1000000m),
                SuggestedMaxCapital = Money.FromUnits(100000000m),
                KeyRisks = new[] { "Inadimplência", "Fraude", "Regulação", "Corrida bancária" },
                KeyOpportunities = new[] { "Escala digital", "Receita recorrente", "Cross-sell", "Baixo custo operacional" }
            };

            _productAttributes = new List<ProductAttributeDefinition>
            {
                Attr("security", "Segurança", 0, 100, 35, "trust"),
                Attr("app_experience", "Experiência do app", 0, 100, 30, "product"),
                Attr("fees_competitiveness", "Competitividade de tarifas", 0, 100, 35, "market"),
                Attr("credit_offer", "Oferta de crédito", 0, 100, 20, "product"),
                Attr("customer_support", "Suporte ao cliente", 0, 100, 30, "service"),
                Attr("compliance", "Compliance", 0, 100, 30, "risk"),
                Attr("trust", "Confiança da marca", 0, 100, 25, "trust"),
                Attr("automation", "Automação", 0, 100, 25, "operations")
            };

            _investments = new List<InvestmentDefinition>
            {
                Inv("bk_security", "Segurança antifraude", "engineering", 50000m, 3000000m, 20, 90, new[]{"bk_security_engineer"}, "Reduzir fraude", 0.2f, new[]{"security","trust","compliance"}, "Fortalece antifraude e proteção de conta."),
                Inv("bk_app", "Evolução do app", "engineering", 30000m, 1500000m, 14, 60, new[]{"bk_software_engineer"}, "Melhor app", 0.15f, new[]{"app_experience","automation"}, "Melhora UX e funcionalidades."),
                Inv("bk_credit", "Modelos de crédito", "rnd", 40000m, 2000000m, 20, 90, new[]{"bk_risk_analyst"}, "Crédito melhor", 0.3f, new[]{"credit_offer","compliance"}, "Melhora concessão e precificação de crédito."),
                Inv("bk_compliance", "Compliance e auditoria", "quality", 25000m, 1200000m, 15, 60, new[]{"bk_compliance"}, "Mais conformidade", 0.1f, new[]{"compliance","trust"}, "Reduz risco regulatório."),
                Inv("bk_support", "Atendimento e suporte", "operations", 10000m, 500000m, 7, 30, new[]{"bk_support"}, "Melhor suporte", 0.05f, new[]{"customer_support","trust"}, "Melhora resolução e satisfação."),
                Inv("bk_marketing", "Aquisição de clientes", "marketing", 15000m, 1000000m, 7, 45, new[]{"bk_marketing"}, "Mais clientes", 0.15f, new[]{"trust","fees_competitiveness"}, "Aumenta base e percepção de valor."),
                Inv("bk_fraud", "Prevenção de fraudes", "engineering", 55000m, 660000m, 21, 63, new[]{"bk_security_engineer"}, "Prevenção de fraudes", 0.16f, new[]{"security","trust"}, "Sinaliza movimentações atípicas para revisão."),
                Inv("bk_reserves", "Gestão de liquidez", "finance", 36000m, 432000m, 14, 42, new[]{"bk_finance"}, "Gestão de liquidez", 0.13f, new[]{"compliance","trust"}, "Simula saques concentrados e revisa metas de reserva."),
                Inv("bk_scoring", "Triagem de crédito", "finance", 30000m, 360000m, 16, 48, new[]{"bk_credit"}, "Triagem de crédito", 0.18f, new[]{"credit_offer","automation"}, "Padroniza a avaliação de pedidos."),
                Inv("bk_rates", "Revisão de tarifas", "finance", 26000m, 312000m, 14, 42, new[]{"bk_economist"}, "Revisão de tarifas", 0.17f, new[]{"fees_competitiveness","credit_offer"}, "Compara custos por perfil de cliente."),
                Inv("bk_audit", "Conciliação automatizada", "finance", 20000m, 240000m, 12, 36, new[]{"bk_accountant"}, "Conciliação automatizada", 0.11f, new[]{"compliance","automation"}, "Identifica divergências nos relatórios."),
                Inv("bk_services", "Serviços empresariais", "operations", 65000m, 780000m, 22, 66, new[]{"bk_manager"}, "Serviços empresariais", 0.22f, new[]{"customer_support","app_experience"}, "Cria atendimento especializado para negócios."),
                Inv("bk_infra", "Redundância de serviços", "engineering", 80000m, 960000m, 27, 81, new[]{"bk_software_engineer"}, "Redundância de serviços", 0.19f, new[]{"app_experience","trust"}, "Melhora a disponibilidade em horários de pico.")
            };

            _roles = new List<JobRoleDefinition>
            {
                Role("bk_software_engineer", "Engenheiro de Software", "engineering", 7000m, 30000m, new[]{"backend","mobile","security"}, 3),
                Role("bk_security_engineer", "Engenheiro de Segurança", "engineering", 9000m, 35000m, new[]{"security","fraud"}, 4),
                Role("bk_risk_analyst", "Analista de Risco", "rnd", 7000m, 28000m, new[]{"risk","credit","data"}, 3),
                Role("bk_compliance", "Especialista em Compliance", "quality", 6000m, 22000m, new[]{"compliance","audit"}, 3),
                Role("bk_support", "Analista de Suporte", "operations", 2500m, 8000m, new[]{"support","service"}, 1),
                Role("bk_marketing", "Marketing de Aquisição", "marketing", 4000m, 15000m, new[]{"marketing","growth"}, 2),
                Role("bk_finance", "Analista financeiro", "finance", 5900m, 17700m, new[]{"liquidity","analysis"}, 3),
                Role("bk_credit", "Analista de crédito", "finance", 5100m, 15300m, new[]{"scoring","credit"}, 3),
                Role("bk_economist", "Economista", "finance", 8200m, 24600m, new[]{"macro","forecast"}, 3),
                Role("bk_accountant", "Contador", "finance", 5400m, 16200m, new[]{"audit","accounting"}, 3),
                Role("bk_manager", "Gerente de serviços", "operations", 7400m, 22200m, new[]{"products","services"}, 3)
            };
        }

        public SectorDescriptor Descriptor => _descriptor;
        public IReadOnlyList<InvestmentDefinition> Investments => _investments;
        public IReadOnlyList<JobRoleDefinition> Roles => _roles;
        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes => _productAttributes;

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            var company = new Company(name, SectorId.Banking.ToString(), isPlayerControlled: true, foundedDate);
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
