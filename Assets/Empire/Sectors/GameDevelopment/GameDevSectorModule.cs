using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;

namespace Empire.Sectors.GameDevelopment
{
    public sealed class GameDevSectorModule : ISectorModule
    {
        private readonly SectorDescriptor _descriptor;
        private readonly List<InvestmentDefinition> _investments;
        private readonly List<JobRoleDefinition> _roles;
        private readonly List<ProductAttributeDefinition> _productAttributes;

        public GameDevSectorModule()
        {
            _descriptor = new SectorDescriptor
            {
                Id = SectorId.GameDevelopment,
                Name = "Game Development",
                Description = "Estúdio de jogos: criação, publicação e live ops. Compete por gameplay, polimento, retenção e monetização.",
                SuggestedMinCapital = Money.FromUnits(100000m),
                SuggestedMaxCapital = Money.FromUnits(10000000m),
                KeyRisks = new[] { "Atraso de produção", "Recepção ruim", "Custo de live ops", "Cancelamento" },
                KeyOpportunities = new[] { "IP forte", "Comunidade", "Receita recorrente", "Publishing" }
            };

            _productAttributes = new List<ProductAttributeDefinition>
            {
                Attr("gameplay", "Gameplay", 0, 100, 35, "core"),
                Attr("graphics", "Gráficos", 0, 100, 30, "core"),
                Attr("story", "História", 0, 100, 25, "core"),
                Attr("performance", "Performance", 0, 100, 35, "tech"),
                Attr("content", "Conteúdo", 0, 100, 30, "core"),
                Attr("monetization", "Monetização", 0, 100, 25, "business"),
                Attr("retention", "Retenção", 0, 100, 25, "liveops"),
                Attr("polish", "Polimento", 0, 100, 30, "quality"),
                Attr("stability", "Estabilidade", 0, 100, 30, "quality"),
                Attr("originality", "Originalidade", 0, 100, 30, "core"),
                Attr("audio", "Áudio", 0, 100, 30, "core"),
                Attr("animation", "Animação", 0, 100, 30, "core"),
                Attr("ai", "Inteligência artificial", 0, 100, 30, "tech"),
                Attr("physics", "Física", 0, 100, 30, "tech"),
                Attr("ui", "Interface", 0, 100, 30, "quality"),
                Attr("multiplayer", "Multiplayer", 0, 100, 30, "tech")
            };

            _investments = new List<InvestmentDefinition>
            {
                Inv("gd_gameplay", "Melhoria de gameplay", "rnd", 15000m, 500000m, 10, 45, new[]{"gd_game_designer"}, "Gameplay melhor", 0.2f, new[]{"gameplay","retention"}, "Refina loop principal e diversão."),
                Inv("gd_art", "Arte e gráficos", "rnd", 20000m, 700000m, 15, 60, new[]{"gd_artist"}, "Visual melhor", 0.15f, new[]{"graphics","polish"}, "Melhora direção de arte e apresentação."),
                Inv("gd_content", "Conteúdo e níveis", "engineering", 20000m, 800000m, 20, 90, new[]{"gd_game_designer","gd_programmer"}, "Mais conteúdo", 0.25f, new[]{"content","retention"}, "Expande conteúdo jogável."),
                Inv("gd_perf", "Otimização", "engineering", 10000m, 300000m, 7, 30, new[]{"gd_programmer"}, "Performance", 0.1f, new[]{"performance","polish"}, "Melhora FPS/estabilidade."),
                Inv("gd_liveops", "Live ops", "operations", 10000m, 400000m, 10, 45, new[]{"gd_producer"}, "Retenção", 0.2f, new[]{"retention","monetization"}, "Eventos, passes e operação ao vivo."),
                Inv("gd_qa", "QA e polimento", "quality", 8000m, 250000m, 7, 30, new[]{"gd_qa"}, "Menos bugs", 0.1f, new[]{"polish","performance"}, "Reduz bugs e melhora acabamento."),
                Inv("gd_marketing", "Marketing e comunidade", "marketing", 8000m, 600000m, 7, 45, new[]{"gd_marketing"}, "Mais alcance", 0.15f, new[]{"retention","monetization"}, "Cresce wishlist/comunidade e conversão."),
                Inv("gd_rendering", "Renderização", "engineering", 18000m, 216000m, 20, 60, new[]{"gd_render"}, "Renderização", 0.22f, new[]{"graphics","performance"}, "Otimiza iluminação e sombras para cenas complexas."),
                Inv("gd_textures", "Texturas", "rnd", 6000m, 72000m, 8, 24, new[]{"gd_artist"}, "Texturas", 0.1f, new[]{"graphics","polish"}, "Refina materiais e superfícies de perto."),
                Inv("gd_modeling", "Modelagem 3D", "rnd", 12000m, 144000m, 14, 42, new[]{"gd_modeler"}, "Modelagem 3D", 0.15f, new[]{"graphics","content"}, "Cria novos personagens e cenários."),
                Inv("gd_animation", "Animação", "rnd", 9000m, 108000m, 12, 36, new[]{"gd_animator"}, "Animação", 0.14f, new[]{"animation","polish"}, "Suaviza a transição entre movimentos."),
                Inv("gd_mocap", "Captura de movimento", "rnd", 28000m, 336000m, 24, 72, new[]{"gd_animator"}, "Captura de movimento", 0.24f, new[]{"animation","story"}, "Registra gestos para cenas dramáticas."),
                Inv("gd_ai", "Comportamento de NPCs", "engineering", 15000m, 180000m, 18, 54, new[]{"gd_ai_engineer"}, "Comportamento de NPCs", 0.23f, new[]{"ai","gameplay"}, "Adiciona decisões táticas e rotas alternativas."),
                Inv("gd_combat", "Sistemas de combate", "rnd", 9000m, 108000m, 14, 42, new[]{"gd_game_designer"}, "Sistemas de combate", 0.19f, new[]{"gameplay","animation"}, "Ajusta golpes, defesas e tempo de reação."),
                Inv("gd_physics", "Física de objetos", "engineering", 13000m, 156000m, 15, 45, new[]{"gd_programmer"}, "Física de objetos", 0.19f, new[]{"physics","stability"}, "Corrige colisões e interações entre objetos."),
                Inv("gd_story", "Narrativa", "rnd", 7000m, 84000m, 12, 36, new[]{"gd_writer"}, "Narrativa", 0.14f, new[]{"story","originality"}, "Cria ramificações e desfechos próprios."),
                Inv("gd_voice", "Dublagem", "rnd", 14000m, 168000m, 12, 36, new[]{"gd_writer"}, "Dublagem", 0.16f, new[]{"audio","story"}, "Dirige e grava as falas do elenco."),
                Inv("gd_music", "Trilha sonora", "rnd", 8000m, 96000m, 10, 30, new[]{"gd_composer"}, "Trilha sonora", 0.11f, new[]{"audio","originality"}, "Compõe temas que reagem às ações do jogador."),
                Inv("gd_servers", "Servidores dedicados", "operations", 11000m, 132000m, 10, 30, new[]{"gd_online"}, "Servidores dedicados", 0.18f, new[]{"multiplayer","stability"}, "Reduz desconexões durante as partidas."),
                Inv("gd_tools", "Ferramentas internas", "engineering", 12000m, 144000m, 15, 45, new[]{"gd_programmer"}, "Ferramentas internas", 0.15f, new[]{"content","stability"}, "Valida fases antes da publicação."),
                Inv("gd_engine", "Engine própria", "engineering", 65000m, 780000m, 70, 210, new[]{"gd_render"}, "Engine própria", 0.38f, new[]{"performance","graphics","physics"}, "Cria tecnologia de renderização e simulação para o projeto."),
                Inv("gd_prototype", "Protótipo experimental", "rnd", 8000m, 96000m, 10, 30, new[]{"gd_director"}, "Protótipo experimental", 0.26f, new[]{"originality","gameplay"}, "Testa uma mecânica inédita."),
                Inv("gd_ui_program", "Acessibilidade da interface", "rnd", 6000m, 72000m, 7, 21, new[]{"gd_ui"}, "Acessibilidade da interface", 0.09f, new[]{"ui","retention"}, "Reorganiza menus e melhora a leitura dos objetivos."),
                Inv("gd_online_program", "Partidas por habilidade", "operations", 16000m, 192000m, 17, 51, new[]{"gd_online"}, "Partidas por habilidade", 0.22f, new[]{"multiplayer","retention"}, "Equilibra os times nas partidas online.")
            };

            _roles = new List<JobRoleDefinition>
            {
                Role("gd_game_designer", "Game Designer", "rnd", 4000m, 16000m, new[]{"design","balance"}, 3),
                Role("gd_programmer", "Programador de Jogos", "engineering", 5000m, 18000m, new[]{"code","engine"}, 3),
                Role("gd_artist", "Artista", "rnd", 3500m, 14000m, new[]{"art","ui"}, 2),
                Role("gd_producer", "Produtor", "operations", 6000m, 20000m, new[]{"management","production"}, 4),
                Role("gd_qa", "QA Tester", "quality", 3000m, 9000m, new[]{"qa","testing"}, 1),
                Role("gd_marketing", "Marketing de Jogos", "marketing", 3500m, 12000m, new[]{"marketing","community"}, 2),
                Role("gd_modeler", "Artista 3D", "rnd", 4200m, 12600m, new[]{"3d","modeling"}, 2),
                Role("gd_animator", "Animador", "rnd", 4200m, 12600m, new[]{"rigging","animation"}, 2),
                Role("gd_writer", "Roteirista", "rnd", 3600m, 10800m, new[]{"narrative","dialogue"}, 2),
                Role("gd_composer", "Compositor", "rnd", 3900m, 11700m, new[]{"music","sound"}, 2),
                Role("gd_render", "Engenheiro gráfico", "engineering", 7500m, 22500m, new[]{"rendering","shaders"}, 3),
                Role("gd_ai_engineer", "Especialista em IA de jogos", "engineering", 6800m, 20400m, new[]{"ai","pathfinding"}, 3),
                Role("gd_director", "Diretor criativo", "rnd", 8500m, 25500m, new[]{"direction","design"}, 3),
                Role("gd_online", "Engenheiro de serviços online", "operations", 5900m, 17700m, new[]{"servers","network"}, 3),
                Role("gd_ui", "Designer de interface", "rnd", 4100m, 12300m, new[]{"usability","ui"}, 2)
            };
        }

        public SectorDescriptor Descriptor => _descriptor;
        public IReadOnlyList<InvestmentDefinition> Investments => _investments;
        public IReadOnlyList<JobRoleDefinition> Roles => _roles;
        public IReadOnlyList<ProductAttributeDefinition> ProductAttributes => _productAttributes;

        public Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            var company = new Company(name, SectorId.GameDevelopment.ToString(), isPlayerControlled: true, foundedDate);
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
