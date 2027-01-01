using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.Automotive
{
    public sealed class AutomotiveSectorModule : ISectorModule
    {
        public SectorDescriptor Descriptor { get; } = new SectorDescriptor
        {
            Id = SectorId.Automotive,
            Name = "Montadora de Veículos",
            Description = "Projete, teste e produza veículos. Compete por conforto, segurança, desempenho, custo e confiabilidade.",
            SuggestedMinCapital = Money.FromUnits(2_000_000m),
            SuggestedMaxCapital = Money.FromUnits(200_000_000m),
            KeyRisks = new[] { "Custo industrial alto", "Recall/defeitos", "Baixa demanda por segmento", "Complexidade de produção" },
            KeyOpportunities = new[] { "Linha completa de modelos", "Eletrificação", "Brand premium", "Contratos de frota" }
        };

        public IReadOnlyList<InvestmentDefinition> Investments { get; } = new List<InvestmentDefinition>
        {
            Inv("auto_engine", "Engenharia de motores", "engineering", 100_000m, 10_000_000m, 30, 180, new[]{"mechanical_engineer","automotive_engineer"}, "Melhorar motor", 0.25f, new[]{"power","torque","fuel_efficiency"}, "Mais desempenho/eficiência."),
            Inv("auto_safety", "Segurança estrutural", "engineering", 80_000m, 8_000_000m, 30, 150, new[]{"safety_engineer","automotive_engineer"}, "Melhorar segurança", 0.20f, new[]{"safety"}, "Melhora crash tests e confiança."),
            Inv("auto_comfort_seats", "Conforto dos bancos", "engineering", 20_000m, 1_000_000m, 14, 60, new[]{"ergonomics_specialist","designer"}, "Melhorar bancos", 0.05f, new[]{"seat_comfort","interior_quality"}, "Aumenta conforto percebido."),
            Inv("auto_interior", "Acabamento interno", "engineering", 30_000m, 2_000_000m, 14, 75, new[]{"designer","materials_specialist"}, "Melhorar interior", 0.10f, new[]{"interior_quality","noise_isolation"}, "Aumenta percepção de qualidade."),
            Inv("auto_aero", "Aerodinâmica", "rnd", 50_000m, 4_000_000m, 21, 120, new[]{"automotive_engineer"}, "Reduzir arrasto", 0.20f, new[]{"aerodynamics","fuel_efficiency","top_speed"}, "Melhora consumo e velocidade."),
            Inv("auto_suspension", "Suspensão", "engineering", 40_000m, 3_000_000m, 21, 90, new[]{"mechanical_engineer"}, "Melhorar suspensão", 0.15f, new[]{"comfort","handling"}, "Melhora conforto/dirigibilidade."),
            Inv("auto_brakes", "Freios", "engineering", 30_000m, 2_500_000m, 21, 90, new[]{"mechanical_engineer","safety_engineer"}, "Melhorar freios", 0.10f, new[]{"safety","handling"}, "Reduz distância de frenagem."),
            Inv("auto_ev_battery", "Baterias EV", "rnd", 200_000m, 20_000_000m, 45, 240, new[]{"electrical_engineer","materials_specialist"}, "Melhorar bateria", 0.35f, new[]{"range","efficiency"}, "Mais autonomia para elétricos."),
            Inv("auto_production", "Automação industrial", "operations", 150_000m, 30_000_000m, 45, 240, new[]{"production_technician","mechanical_engineer"}, "Aumentar eficiência fabril", 0.20f, new[]{"production_efficiency","build_quality"}, "Reduz custo unitário e defeitos."),
            Inv("auto_quality_control", "Controle de qualidade", "quality", 25_000m, 2_000_000m, 14, 60, new[]{"quality_inspector"}, "Reduzir defeitos", 0.05f, new[]{"reliability","build_quality"}, "Menos recalls e falhas."),
            Inv("auto_sound", "Isolamento da cabine", "rnd", 45000m, 540000m, 20, 60, new[]{"auto_acoustics"}, "Isolamento da cabine", 0.13f, new[]{"noise_isolation","comfort"}, "Atenua ruídos do motor e da estrada."),
            Inv("auto_media", "Central multimídia", "engineering", 60000m, 720000m, 25, 75, new[]{"auto_embedded"}, "Central multimídia", 0.18f, new[]{"interior_quality","comfort"}, "Integra navegação e controles ao painel."),
            Inv("auto_climate", "Climatização dos bancos", "engineering", 54000m, 648000m, 22, 66, new[]{"auto_embedded"}, "Climatização dos bancos", 0.15f, new[]{"seat_comfort","comfort"}, "Instala aquecimento e ventilação nos assentos."),
            Inv("auto_weight", "Redução de peso", "rnd", 95000m, 1140000m, 35, 105, new[]{"materials_specialist"}, "Redução de peso", 0.24f, new[]{"handling","fuel_efficiency"}, "Substitui peças pesadas por ligas leves."),
            Inv("auto_electric", "Motor elétrico", "engineering", 190000m, 2280000m, 45, 135, new[]{"electrical_engineer"}, "Motor elétrico", 0.29f, new[]{"efficiency","torque","range"}, "Aprimora entrega de torque e autonomia."),
            Inv("auto_endurance", "Ensaio de durabilidade", "quality", 50000m, 600000m, 25, 75, new[]{"test_driver"}, "Ensaio de durabilidade", 0.14f, new[]{"reliability","build_quality"}, "Identifica desgastes em percursos prolongados.")
        };

        public IReadOnlyList<JobRoleDefinition> Roles { get; } = new List<JobRoleDefinition>
        {
            Role("mechanical_engineer", "Engenheiro Mecânico", "engineering", 9000m, 50000m, new[]{"mechanics","cad"}, 3),
            Role("automotive_engineer", "Engenheiro Automotivo", "engineering", 10000m, 60000m, new[]{"vehicle","powertrain"}, 4),
            Role("designer", "Designer Industrial", "rnd", 7000m, 35000m, new[]{"design","styling"}, 3),
            Role("materials_specialist", "Especialista em Materiais", "rnd", 8000m, 40000m, new[]{"materials","durability"}, 3),
            Role("electrical_engineer", "Engenheiro Elétrico", "engineering", 9000m, 50000m, new[]{"electronics","ev"}, 3),
            Role("safety_engineer", "Especialista em Segurança", "quality", 9000m, 45000m, new[]{"safety","tests"}, 3),
            Role("production_technician", "Técnico de Produção", "operations", 4000m, 18000m, new[]{"assembly","process"}, 2),
            Role("ergonomics_specialist", "Especialista em Ergonomia", "rnd", 7000m, 30000m, new[]{"ergonomics","comfort"}, 3),
            Role("test_driver", "Piloto de Teste", "quality", 5000m, 25000m, new[]{"driving","feedback"}, 2),
            Role("quality_inspector", "Inspetor de Qualidade", "quality", 3500m, 15000m, new[]{"inspection","qa"}, 2),
            Role("auto_acoustics", "Engenheiro acústico", "rnd", 7200m, 21600m, new[]{"acoustics","materials"}, 3),
            Role("auto_embedded", "Engenheiro de sistemas embarcados", "engineering", 8500m, 25500m, new[]{"firmware","electronics"}, 3)
        };

        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes { get; } = new List<ProductAttributeDefinition>
        {
            Attr("power", "Potência", 0, 100, 35, "performance"),
            Attr("torque", "Torque", 0, 100, 35, "performance"),
            Attr("fuel_efficiency", "Eficiência/Consumo", 0, 100, 40, "economics"),
            Attr("safety", "Segurança", 0, 100, 35, "quality"),
            Attr("comfort", "Conforto", 0, 100, 30, "comfort"),
            Attr("seat_comfort", "Conforto dos bancos", 0, 100, 30, "comfort"),
            Attr("interior_quality", "Qualidade do interior", 0, 100, 25, "comfort"),
            Attr("noise_isolation", "Isolamento acústico", 0, 100, 25, "comfort"),
            Attr("aerodynamics", "Aerodinâmica", 0, 100, 30, "performance"),
            Attr("handling", "Dirigibilidade", 0, 100, 35, "performance"),
            Attr("reliability", "Confiabilidade", 0, 100, 35, "quality"),
            Attr("build_quality", "Qualidade de fabricação", 0, 100, 30, "quality"),
            Attr("production_efficiency", "Eficiência de produção", 0, 100, 25, "operations"),
            Attr("range", "Autonomia (EV)", 0, 100, 0, "performance"),
            Attr("top_speed", "Velocidade máxima", 0, 100, 35, "performance"),
            Attr("efficiency", "Eficiência elétrica", 0, 100, 30, "economics")
        };

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            Company company = new Company(name, "Automotive", true, foundedDate);
            company.Country = country;
            company.City = city;
            company.EnsureDefaultDepartments();
            company.CashOnHand = initialCapital;
            company.Ledger.Post(foundedDate, "Aporte inicial de capital",
                new LedgerEntryLine("1000", initialCapital, Money.Zero, "Caixa"),
                new LedgerEntryLine("3000", Money.Zero, initialCapital, "Capital social"));
            return company;
        }

        private static InvestmentDefinition Inv(string id, string name, string dept, decimal minCost, decimal maxCost, int minDays, int maxDays, string[] roles, string goal, float risk, string[] attrs, string benefit)
        {
            return new InvestmentDefinition
            {
                Id = id, Name = name, DepartmentId = dept,
                MinCost = Money.FromUnits(minCost), MaxCost = Money.FromUnits(maxCost),
                MinDays = minDays, MaxDays = maxDays,
                RequiredRoles = roles, Goal = goal, Risk = risk,
                AffectedAttributes = attrs, ExpectedBenefit = benefit
            };
        }

        private static JobRoleDefinition Role(string id, string name, string dept, decimal minSal, decimal maxSal, string[] skills, int seniority)
        {
            return new JobRoleDefinition { Id = id, Name = name, DepartmentId = dept, MinSalary = Money.FromUnits(minSal), MaxSalary = Money.FromUnits(maxSal), CoreSkills = skills, Seniority = seniority };
        }

        private static ProductAttributeDefinition Attr(string id, string name, float min, float max, float def, string category)
        {
            return new ProductAttributeDefinition { Id = id, Name = name, MinValue = min, MaxValue = max, DefaultValue = def, Category = category };
        }
    }
}

