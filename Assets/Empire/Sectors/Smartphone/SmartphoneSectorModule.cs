using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.Smartphone
{
    public sealed class SmartphoneSectorModule : ISectorModule
    {
        private readonly SectorDescriptor _descriptor;
        private readonly List<InvestmentDefinition> _investments;
        private readonly List<JobRoleDefinition> _roles;
        private readonly List<ProductAttributeDefinition> _productAttributes;

        public SmartphoneSectorModule()
        {
            _descriptor = new SectorDescriptor
            {
                Id = SectorId.Smartphone,
                Name = "Smartphones",
                Description = "Design, fabricação e venda de smartphones. Compete por hardware, câmera, bateria, software e marca.",
                SuggestedMinCapital = Money.FromUnits(500000m),
                SuggestedMaxCapital = Money.FromUnits(50000000m),
                KeyRisks = new[] { "Cadeia de suprimentos", "Concorrência brutal", "Defeitos de hardware", "Guerra de preço" },
                KeyOpportunities = new[] { "Marca forte", "Ecossistema", "Margem premium", "Contratos com operadoras" }
            };

            _productAttributes = new List<ProductAttributeDefinition>
            {
                Attr("performance", "Desempenho", 0, 100, 35, "core"),
                Attr("camera", "Câmera", 0, 100, 30, "core"),
                Attr("battery", "Bateria", 0, 100, 35, "core"),
                Attr("display", "Tela", 0, 100, 30, "core"),
                Attr("build_quality", "Qualidade de construção", 0, 100, 35, "quality"),
                Attr("software", "Software/UX", 0, 100, 30, "software"),
                Attr("connectivity", "Conectividade", 0, 100, 30, "tech"),
                Attr("durability", "Durabilidade", 0, 100, 30, "quality"),
                Attr("price_competitiveness", "Competitividade de preço", 0, 100, 40, "market"),
                Attr("brand_appeal", "Apelo de marca", 0, 100, 25, "market")
            };

            _investments = new List<InvestmentDefinition>
            {
                Inv("sp_soc", "Otimização de SoC", "engineering", 50000m, 2000000m, 20, 90, new[]{"sp_hw_engineer"}, "Mais desempenho", 0.25f, new[]{"performance","battery"}, "Melhora chip e otimização térmica."),
                Inv("sp_camera", "Módulo de câmera", "rnd", 40000m, 1500000m, 15, 70, new[]{"sp_camera_engineer"}, "Melhor câmera", 0.2f, new[]{"camera"}, "Melhora foto/vídeo e processamento de imagem."),
                Inv("sp_battery", "Bateria e eficiência", "rnd", 30000m, 1200000m, 15, 60, new[]{"sp_hw_engineer"}, "Mais autonomia", 0.15f, new[]{"battery","durability"}, "Aumenta autonomia e vida útil da bateria."),
                Inv("sp_display", "Tela premium", "engineering", 30000m, 1000000m, 10, 50, new[]{"sp_design_engineer"}, "Melhor tela", 0.15f, new[]{"display","brand_appeal"}, "Melhora brilho, taxa de atualização e percepção premium."),
                Inv("sp_software", "Software/UX", "engineering", 20000m, 900000m, 14, 60, new[]{"sp_sw_engineer"}, "Melhor UX", 0.2f, new[]{"software","performance"}, "Melhora fluidez e recursos do sistema."),
                Inv("sp_quality", "Controle de qualidade", "quality", 15000m, 500000m, 10, 40, new[]{"sp_qa_engineer"}, "Menos defeitos", 0.1f, new[]{"build_quality","durability"}, "Reduz defeitos e devoluções."),
                Inv("sp_marketing", "Campanha de marca", "marketing", 10000m, 800000m, 7, 30, new[]{"sp_marketing"}, "Marca forte", 0.1f, new[]{"brand_appeal","price_competitiveness"}, "Aumenta percepção de marca e demanda."),
                Inv("sp_night", "Fotografia noturna", "rnd", 30000m, 360000m, 16, 48, new[]{"sp_camera_engineer"}, "Fotografia noturna", 0.2f, new[]{"camera","software"}, "Combina exposições em baixa luz."),
                Inv("sp_cooling", "Câmara de vapor", "engineering", 42000m, 504000m, 20, 60, new[]{"sp_thermal"}, "Câmara de vapor", 0.18f, new[]{"performance","durability"}, "Evita quedas de desempenho em jogos longos."),
                Inv("sp_charge", "Carregamento adaptativo", "engineering", 40000m, 480000m, 22, 66, new[]{"sp_energy"}, "Carregamento adaptativo", 0.21f, new[]{"battery","durability"}, "Reduz o desgaste das células."),
                Inv("sp_radio_program", "Ajuste de antenas", "engineering", 36000m, 432000m, 15, 45, new[]{"sp_radio"}, "Ajuste de antenas", 0.15f, new[]{"connectivity","battery"}, "Estabiliza a conexão em áreas de sinal fraco."),
                Inv("sp_updates", "Atualizações de segurança", "engineering", 20000m, 240000m, 14, 42, new[]{"sp_os"}, "Atualizações de segurança", 0.12f, new[]{"software","durability"}, "Prolonga o suporte ao sistema."),
                Inv("sp_assistant", "Assistente de IA", "engineering", 55000m, 660000m, 24, 72, new[]{"sp_sw_engineer"}, "Assistente de IA", 0.26f, new[]{"software","brand_appeal"}, "Integra comandos de voz aos aplicativos."),
                Inv("sp_cost", "Padronização de componentes", "operations", 22000m, 264000m, 14, 42, new[]{"sp_supply_manager"}, "Padronização de componentes", 0.18f, new[]{"price_competitiveness","build_quality"}, "Simplifica compras e montagem.")
            };

            _roles = new List<JobRoleDefinition>
            {
                Role("sp_hw_engineer", "Engenheiro de Hardware", "engineering", 6000m, 22000m, new[]{"hardware","electronics"}, 3),
                Role("sp_sw_engineer", "Engenheiro de Software Mobile", "engineering", 5000m, 18000m, new[]{"mobile","software"}, 3),
                Role("sp_camera_engineer", "Engenheiro de Câmera", "rnd", 7000m, 24000m, new[]{"imaging","optics"}, 4),
                Role("sp_design_engineer", "Designer de Produto", "rnd", 4500m, 16000m, new[]{"design","ux"}, 2),
                Role("sp_qa_engineer", "Engenheiro de Qualidade", "quality", 4000m, 14000m, new[]{"qa","testing"}, 2),
                Role("sp_supply_manager", "Gestor de Suprimentos", "operations", 6000m, 20000m, new[]{"supply_chain"}, 4),
                Role("sp_marketing", "Especialista de Marketing", "marketing", 3500m, 12000m, new[]{"marketing","brand"}, 2),
                Role("sp_thermal", "Engenheiro térmico", "engineering", 7500m, 22500m, new[]{"thermals","cooling"}, 3),
                Role("sp_energy", "Especialista em baterias", "engineering", 6800m, 20400m, new[]{"battery","charging"}, 3),
                Role("sp_os", "Especialista em sistemas operacionais", "engineering", 7900m, 23700m, new[]{"system","updates"}, 3),
                Role("sp_radio", "Engenheiro eletrônico", "engineering", 7200m, 21600m, new[]{"antennas","radio"}, 3)
            };
        }

        public SectorDescriptor Descriptor => _descriptor;
        public IReadOnlyList<InvestmentDefinition> Investments => _investments;
        public IReadOnlyList<JobRoleDefinition> Roles => _roles;
        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes => _productAttributes;

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            var company = new Company(name, SectorId.Smartphone.ToString(), isPlayerControlled: true, foundedDate);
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
