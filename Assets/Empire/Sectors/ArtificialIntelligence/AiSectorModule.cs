using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.ArtificialIntelligence
{
    public sealed class AiSectorModule : ISectorModule
    {
        public SectorDescriptor Descriptor { get; } = new SectorDescriptor
        {
            Id = SectorId.ArtificialIntelligence,
            Name = "Inteligência Artificial",
            Description = "Desenvolva modelos, APIs e produtos de IA. Compete por qualidade, custo de inferência, reputação e capacidade de infraestrutura.",
            SuggestedMinCapital = Money.FromUnits(500_000m),
            SuggestedMaxCapital = Money.FromUnits(50_000_000m),
            KeyRisks = new[] { "Custo alto de treino/servidores", "Modelo inferior ao concorrente", "Alucinação/segurança", "Guerra de preços" },
            KeyOpportunities = new[] { "Contratos B2B/API", "Escala global", "Especialização por nicho", "Modelos leves eficientes" }
        };

        public IReadOnlyList<InvestmentDefinition> Investments { get; } = new List<InvestmentDefinition>
        {
            Inv("ai_training", "Treinamento inicial", "rnd", 50_000m, 5_000_000m, 14, 90, new[]{"ml_engineer","data_scientist"}, "Treinar modelo base", 0.25f, new[]{"reasoning","coding","math","knowledge"}, "Aumenta capacidades base do modelo."),
            Inv("ai_post_training", "Pós-treinamento", "rnd", 20_000m, 1_000_000m, 7, 45, new[]{"ml_engineer","model_evaluator"}, "Refinar comportamento", 0.15f, new[]{"instruction_following","reliability","safety"}, "Melhora alinhamento e uso real."),
            Inv("ai_data_quality", "Qualidade de dados", "rnd", 10_000m, 800_000m, 7, 60, new[]{"data_scientist"}, "Melhorar dataset", 0.10f, new[]{"factual_accuracy","knowledge","coding"}, "Reduz erros e melhora cobertura."),
            Inv("ai_reasoning", "Melhoria de raciocínio", "rnd", 30_000m, 2_000_000m, 14, 75, new[]{"ai_researcher","ml_engineer"}, "Aumentar reasoning", 0.30f, new[]{"reasoning","math"}, "Aumenta desempenho em tarefas complexas."),
            Inv("ai_coding", "Melhoria de programação", "rnd", 20_000m, 1_500_000m, 10, 60, new[]{"ml_engineer","software_engineer"}, "Aumentar coding", 0.20f, new[]{"coding"}, "Melhora geração e depuração de código."),
            Inv("ai_math", "Melhoria de matemática", "rnd", 15_000m, 1_200_000m, 10, 60, new[]{"ai_researcher"}, "Aumentar math", 0.20f, new[]{"math"}, "Melhora resolução matemática."),
            Inv("ai_context", "Contexto maior", "engineering", 40_000m, 3_000_000m, 21, 90, new[]{"ml_engineer","infra_engineer"}, "Expandir janela de contexto", 0.35f, new[]{"context_memory"}, "Permite conversas/documentos maiores."),
            Inv("ai_inference_opt", "Otimização de inferência", "engineering", 15_000m, 1_000_000m, 7, 45, new[]{"inference_engineer"}, "Reduzir custo/latência", 0.15f, new[]{"speed","efficiency","operational_cost"}, "Reduz custo por uso e melhora resposta."),
            Inv("ai_safety", "Segurança e redução de alucinações", "quality", 10_000m, 900_000m, 7, 45, new[]{"safety_specialist","model_evaluator"}, "Aumentar confiabilidade", 0.10f, new[]{"safety","factual_accuracy","reliability"}, "Reduz respostas perigosas/incorretas."),
            Inv("ai_infra", "Infraestrutura de servidores/GPU", "operations", 50_000m, 10_000_000m, 14, 120, new[]{"infra_engineer"}, "Aumentar capacidade", 0.20f, new[]{"capacity","speed"}, "Suporta mais usuários e menor fila."),
            Inv("ai_compression", "Compressão/quantização", "engineering", 10_000m, 700_000m, 7, 30, new[]{"inference_engineer"}, "Criar modelo leve", 0.20f, new[]{"efficiency","speed","operational_cost"}, "Modelo mais barato/rápido com possível perda de qualidade."),
            Inv("ai_arch", "Pesquisa de arquiteturas", "rnd", 90000m, 1080000m, 30, 90, new[]{"ai_researcher"}, "Pesquisa de arquiteturas", 0.32f, new[]{"reasoning","efficiency"}, "Compara arquiteturas simuladas sob o mesmo orçamento."),
            Inv("ai_reinforce", "Aprendizagem por reforço simulada", "rnd", 50000m, 600000m, 20, 60, new[]{"training_specialist"}, "Aprendizagem por reforço simulada", 0.24f, new[]{"instruction_following","tool_use"}, "Avalia decisões com recompensas simuladas."),
            Inv("ai_multimodal", "Dados multimodais", "rnd", 35000m, 420000m, 16, 48, new[]{"data_scientist"}, "Dados multimodais", 0.19f, new[]{"vision","creativity"}, "Amplia a diversidade de imagens e descrições."),
            Inv("ai_datacenter", "Centro de dados", "operations", 180000m, 2160000m, 45, 135, new[]{"infra_engineer"}, "Centro de dados", 0.27f, new[]{"capacity","reliability"}, "Amplia redundância e capacidade de atendimento."),
            Inv("ai_edge", "Distribuição regional", "operations", 45000m, 540000m, 18, 54, new[]{"infra_engineer"}, "Distribuição regional", 0.15f, new[]{"speed","capacity"}, "Aproxima servidores dos usuários."),
            Inv("ai_power", "Eficiência energética", "engineering", 30000m, 360000m, 14, 42, new[]{"inference_engineer"}, "Eficiência energética", 0.17f, new[]{"efficiency","operational_cost"}, "Reduz o consumo por solicitação.")
        };

        public IReadOnlyList<JobRoleDefinition> Roles { get; } = new List<JobRoleDefinition>
        {
            Role("ai_researcher", "Pesquisador de IA", "rnd", 12000m, 80000m, new[]{"research","math","ml"}, 4),
            Role("ml_engineer", "Engenheiro de Machine Learning", "engineering", 9000m, 50000m, new[]{"ml","python","training"}, 3),
            Role("data_scientist", "Cientista de Dados", "rnd", 8000m, 45000m, new[]{"data","statistics","ml"}, 3),
            Role("software_engineer", "Engenheiro de Software", "engineering", 7000m, 40000m, new[]{"backend","apis","systems"}, 3),
            Role("inference_engineer", "Especialista em Inferência", "engineering", 10000m, 55000m, new[]{"optimization","gpu","serving"}, 4),
            Role("infra_engineer", "Engenheiro de Infraestrutura", "operations", 9000m, 50000m, new[]{"cloud","gpu","network"}, 3),
            Role("safety_specialist", "Especialista em Segurança de IA", "quality", 9000m, 45000m, new[]{"safety","policy","eval"}, 3),
            Role("model_evaluator", "Avaliador de Modelos", "quality", 6000m, 30000m, new[]{"evaluation","qa","analysis"}, 2),
            Role("training_specialist", "Especialista em treinamento", "rnd", 11000m, 33000m, new[]{"training","experiments"}, 4)
        };

        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes { get; } = new List<ProductAttributeDefinition>
        {
            Attr("reasoning", "Raciocínio lógico", 0, 100, 35, "capability"),
            Attr("math", "Matemática", 0, 100, 30, "capability"),
            Attr("coding", "Programação", 0, 100, 30, "capability"),
            Attr("knowledge", "Conhecimento geral", 0, 100, 35, "capability"),
            Attr("creativity", "Criatividade", 0, 100, 30, "capability"),
            Attr("instruction_following", "Compreensão de instruções", 0, 100, 35, "capability"),
            Attr("vision", "Visão computacional", 0, 100, 0, "capability"),
            Attr("context_memory", "Memória contextual", 0, 100, 25, "capability"),
            Attr("speed", "Velocidade de resposta", 0, 100, 40, "performance"),
            Attr("reliability", "Confiabilidade", 0, 100, 35, "quality"),
            Attr("factual_accuracy", "Precisão factual", 0, 100, 30, "quality"),
            Attr("safety", "Segurança", 0, 100, 30, "quality"),
            Attr("efficiency", "Eficiência", 0, 100, 30, "performance"),
            Attr("tool_use", "Uso de ferramentas", 0, 100, 10, "capability"),
            Attr("operational_cost", "Custo operacional (menor=melhor)", 0, 100, 50, "economics"),
            Attr("capacity", "Capacidade de atendimento", 0, 100, 30, "operations")
        };

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            Company company = new Company(name, "ArtificialIntelligence", true, foundedDate);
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

