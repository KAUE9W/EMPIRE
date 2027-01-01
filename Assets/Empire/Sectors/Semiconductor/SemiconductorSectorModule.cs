using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.Semiconductor
{
    public sealed class SemiconductorSectorModule : ISectorModule
    {
        private readonly SectorDescriptor _descriptor;
        private readonly List<InvestmentDefinition> _investments;
        private readonly List<JobRoleDefinition> _roles;
        private readonly List<ProductAttributeDefinition> _productAttributes;

        public SemiconductorSectorModule()
        {
            _descriptor = new SectorDescriptor
            {
                Id = SectorId.Semiconductor,
                Name = "Semiconductors",
                Description = "Projeto e fabricação de chips/semicondutores. Compete por performance, eficiência, yield e confiabilidade.",
                SuggestedMinCapital = Money.FromUnits(2000000m),
                SuggestedMaxCapital = Money.FromUnits(100000000m),
                KeyRisks = new[] { "R&D caro", "Risco de yield", "Ciclos longos", "Dependência de fornecedores" },
                KeyOpportunities = new[] { "Contratos B2B", "Barreira técnica alta", "Margens em liderança", "Licenciamento IP" }
            };

            _productAttributes = new List<ProductAttributeDefinition>
            {
                Attr("compute", "Computação", 0, 100, 30, "core"),
                Attr("efficiency", "Eficiência energética", 0, 100, 30, "core"),
                Attr("yield", "Yield", 0, 100, 25, "manufacturing"),
                Attr("node", "Nó/Processo", 0, 100, 20, "tech"),
                Attr("thermals", "Térmica", 0, 100, 30, "core"),
                Attr("reliability", "Confiabilidade", 0, 100, 35, "quality"),
                Attr("cost", "Competitividade de custo", 0, 100, 40, "business")
            };

            _investments = new List<InvestmentDefinition>
            {
                Inv("sc_arch", "Arquitetura de chip", "rnd", 100000m, 5000000m, 30, 120, new[]{"sc_chip_architect"}, "Mais compute", 0.3f, new[]{"compute","efficiency"}, "Melhora arquitetura e IPC."),
                Inv("sc_node", "Processo de fabricação", "engineering", 200000m, 8000000m, 45, 180, new[]{"sc_process_engineer"}, "Nó melhor", 0.4f, new[]{"node","efficiency","yield"}, "Migra/otimiza processo de fabricação."),
                Inv("sc_yield", "Otimização de yield", "operations", 80000m, 3000000m, 20, 90, new[]{"sc_process_engineer"}, "Mais yield", 0.25f, new[]{"yield","cost"}, "Reduz defeitos e custo por wafer."),
                Inv("sc_validation", "Validação e confiabilidade", "quality", 50000m, 1500000m, 15, 60, new[]{"sc_validation_engineer"}, "Mais confiável", 0.15f, new[]{"reliability","thermals"}, "Aumenta confiabilidade e estabilidade térmica."),
                Inv("sc_packaging", "Packaging avançado", "engineering", 70000m, 2500000m, 20, 90, new[]{"sc_hw_engineer"}, "Melhor encapsulamento", 0.2f, new[]{"thermals","compute","cost"}, "Melhora dissipação e densidade."),
                Inv("sc_drivers", "Drivers gráficos", "engineering", 60000m, 720000m, 18, 54, new[]{"sc_driver"}, "Drivers gráficos", 0.14f, new[]{"reliability","compute"}, "Corrige incompatibilidades em jogos."),
                Inv("sc_parallel_program", "Processamento paralelo", "rnd", 120000m, 1440000m, 35, 105, new[]{"sc_parallel"}, "Processamento paralelo", 0.24f, new[]{"compute","efficiency"}, "Distribui trabalho entre unidades computacionais."),
                Inv("sc_cooling", "Refrigeração", "engineering", 70000m, 840000m, 25, 75, new[]{"sc_thermal"}, "Refrigeração", 0.16f, new[]{"thermals","reliability"}, "Sustenta frequências altas por mais tempo."),
                Inv("sc_cache", "Memória cache", "engineering", 95000m, 1140000m, 30, 90, new[]{"sc_micro"}, "Memória cache", 0.21f, new[]{"compute","efficiency"}, "Reduz acessos à memória externa."),
                Inv("sc_materials_program", "Materiais de fabricação", "rnd", 115000m, 1380000m, 42, 126, new[]{"sc_materials"}, "Materiais de fabricação", 0.24f, new[]{"yield","cost"}, "Diminui perdas de wafers."),
                Inv("sc_upscale", "Reconstrução de imagem", "engineering", 75000m, 900000m, 28, 84, new[]{"sc_driver"}, "Reconstrução de imagem", 0.25f, new[]{"compute","efficiency"}, "Eleva a resolução de saída com menos processamento."),
                Inv("sc_ai", "Aceleração de IA", "rnd", 170000m, 2040000m, 45, 135, new[]{"sc_parallel"}, "Aceleração de IA", 0.32f, new[]{"compute","efficiency"}, "Adiciona unidades para cálculos matriciais."),
                Inv("sc_frames", "Geração de quadros", "engineering", 95000m, 1140000m, 35, 105, new[]{"sc_driver"}, "Geração de quadros", 0.29f, new[]{"compute","reliability"}, "Suaviza o movimento com quadros intermediários.")
            };

            _roles = new List<JobRoleDefinition>
            {
                Role("sc_chip_architect", "Arquiteto de Chip", "rnd", 12000m, 45000m, new[]{"architecture","rtl"}, 5),
                Role("sc_process_engineer", "Engenheiro de Processo", "operations", 9000m, 30000m, new[]{"fab","process"}, 4),
                Role("sc_validation_engineer", "Engenheiro de Validação", "quality", 7000m, 22000m, new[]{"validation","testing"}, 3),
                Role("sc_hw_engineer", "Engenheiro de Hardware", "engineering", 7000m, 25000m, new[]{"hardware","packaging"}, 3),
                Role("sc_driver", "Engenheiro de drivers", "engineering", 9200m, 27600m, new[]{"drivers","software"}, 4),
                Role("sc_parallel", "Especialista em computação paralela", "rnd", 11000m, 33000m, new[]{"compute","parallel"}, 4),
                Role("sc_thermal", "Engenheiro térmico", "engineering", 8800m, 26400m, new[]{"cooling","materials"}, 3),
                Role("sc_materials", "Pesquisador de materiais", "rnd", 10200m, 30600m, new[]{"materials","process"}, 4),
                Role("sc_micro", "Engenheiro de microeletrônica", "engineering", 9700m, 29100m, new[]{"circuits","memory"}, 4)
            };
        }

        public SectorDescriptor Descriptor => _descriptor;
        public IReadOnlyList<InvestmentDefinition> Investments => _investments;
        public IReadOnlyList<JobRoleDefinition> Roles => _roles;
        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes => _productAttributes;

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            var company = new Company(name, SectorId.Semiconductor.ToString(), isPlayerControlled: true, foundedDate);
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
