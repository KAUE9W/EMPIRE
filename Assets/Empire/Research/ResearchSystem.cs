using System;
using System.Collections.Generic;
using Empire.Companies;
using Empire.Core;
using Empire.Finance;
using Empire.Products;

namespace Empire.Research
{
    public enum ResearchStatus
    {
        Available = 0,
        InProgress = 1,
        Completed = 2
    }

    public sealed class ResearchNode
    {
        public string Id;
        public string SectorId;
        public string Name;
        public string Description;
        public Money Cost;
        public int Days;
        public string[] BonusAttributes;
        public float BonusAmount;
    }

    public sealed class ResearchState
    {
        public string NodeId;
        public string CompanyId;
        public ResearchStatus Status;
        public int ElapsedDays;
        public float Progress;
        public long SpentCents;
    }

    /// <summary>
    /// Sistema de Pesquisa e Desenvolvimento (R&D) permanente por empresa para todos os 7 setores.
    /// Diferente de investimentos por produto: concluir uma pesquisa melhora produtos atuais e futuros.
    /// </summary>
    public sealed class ResearchSystem
    {
        private readonly Dictionary<string, List<ResearchNode>> _catalog = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<ResearchState> _states = new();

        public ResearchSystem()
        {
            RegisterDefaults();
        }

        private void RegisterDefaults()
        {
            Add("ArtificialIntelligence",
                Node("ai_r_arch", "Arquitetura Transformer+", "Modelos base mais capazes em raciocínio e código.", 120000m, 18, new[]{"reasoning","coding"}, 10f),
                Node("ai_r_train", "Treino distribuído", "Escala clusters GPU com menor custo operacional.", 95000m, 15, new[]{"capacity","efficiency"}, 10f),
                Node("ai_r_align", "Alinhamento & Segurança", "Reduz alucinações e melhora confiabilidade.", 80000m, 12, new[]{"safety","factual_accuracy","reliability"}, 12f),
                Node("ai_r_infer", "Quantização & Inferência", "Acelera respostas e corta custo por milhão de tokens.", 70000m, 10, new[]{"speed","efficiency","operational_cost"}, 10f),
                Node("ai_r_ctx", "Janela de contexto longa", "Suporte a documentos e projetos extensos.", 110000m, 16, new[]{"context_memory","knowledge"}, 12f),
                Node("ai_r_multi", "Multimodalidade & Ferramentas", "Expande visão computacional e uso de APIs.", 100000m, 14, new[]{"vision","tool_use","creativity"}, 12f));

            Add("GameDevelopment",
                Node("gd_r_gfx", "Gráficos avançados", "Iluminação global, shaders PBR e maior fidelidade.", 32000m, 12, new[]{"graphics","polish"}, 12f),
                Node("gd_r_engine", "Engine & Ferramentas", "Mais performance e produtividade em todos os jogos.", 55000m, 18, new[]{"performance","stability","originality"}, 10f),
                Node("gd_r_ai", "IA de NPCs", "Inimigos táticos e mundos mais vivos.", 28000m, 10, new[]{"ai","gameplay"}, 12f),
                Node("gd_r_phys", "Física realista", "Colisões e destruição interativa.", 30000m, 11, new[]{"physics","stability"}, 12f),
                Node("gd_r_mp", "Infra Multiplayer", "Netcode dedicado e retenção online.", 36000m, 14, new[]{"multiplayer","retention"}, 12f),
                Node("gd_r_audio", "Áudio & Narrativa", "Trilha adaptativa e cenas imersivas.", 22000m, 9, new[]{"audio","story","animation"}, 10f));

            Add("Automotive",
                Node("auto_r_ev", "Plataforma elétrica (EV)", "Baterias de alta densidade e maior autonomia.", 450000m, 24, new[]{"range","efficiency"}, 12f),
                Node("auto_r_safe", "Segurança ativa", "Frenagem autônoma e melhor nota NCAP.", 280000m, 16, new[]{"safety","reliability"}, 12f),
                Node("auto_r_aero", "Túnel de vento & Aero", "Menor arrasto, mais velocidade e menor consumo.", 220000m, 14, new[]{"aerodynamics","fuel_efficiency","top_speed"}, 10f),
                Node("auto_r_fab", "Automação fabril", "Menos defeitos e maior eficiência industrial.", 350000m, 20, new[]{"production_efficiency","build_quality"}, 12f),
                Node("auto_r_mat", "Ligas leves", "Melhor dirigibilidade e redução de peso.", 260000m, 15, new[]{"handling","power","torque"}, 10f),
                Node("auto_r_cab", "Conforto premium", "Cabine silenciosa e acabamento superior.", 180000m, 12, new[]{"comfort","seat_comfort","interior_quality","noise_isolation"}, 10f));

            Add("Smartphone",
                Node("sp_r_soc", "SoC próprio", "Salto em desempenho e eficiência térmica.", 220000m, 18, new[]{"performance","battery"}, 12f),
                Node("sp_r_cam", "Óptica computacional", "Melhora foto noturna e nota DXOMARK.", 160000m, 14, new[]{"camera","software"}, 12f),
                Node("sp_r_bat", "Bateria alta densidade", "Mais horas de tela e maior durabilidade.", 140000m, 12, new[]{"battery","durability"}, 12f),
                Node("sp_r_oled", "Tela OLED LTPO", "Brilho superior e apelo premium.", 150000m, 13, new[]{"display","brand_appeal"}, 12f),
                Node("sp_r_os", "Sistema operacional", "Fluidez, segurança e ecossistema.", 130000m, 12, new[]{"software","connectivity"}, 10f),
                Node("sp_r_qa", "Engenharia de chassi", "Reduz devoluções (RMA) e defeitos.", 110000m, 10, new[]{"build_quality","price_competitiveness"}, 10f));

            Add("Semiconductor",
                Node("sc_r_euv", "Litografia EUV", "Avança nó de fabricação em nanômetros.", 600000m, 25, new[]{"node","efficiency"}, 12f),
                Node("sc_r_par", "Arquitetura paralela", "Mais poder de computação por watt.", 400000m, 18, new[]{"compute","efficiency"}, 12f),
                Node("sc_r_yld", "Controle de yield", "Reduz desperdício de wafers na fábrica.", 320000m, 16, new[]{"yield","cost"}, 12f),
                Node("sc_r_pkg", "Packaging 3D", "Melhor dissipação térmica e densidade.", 280000m, 15, new[]{"thermals","compute"}, 10f),
                Node("sc_r_drv", "Drivers & Microcódigo", "Estabilidade e confiabilidade em produção.", 190000m, 12, new[]{"reliability","compute"}, 10f),
                Node("sc_r_mat", "Novos materiais", "Suporte a frequências altas e menor perda.", 350000m, 18, new[]{"yield","thermals","cost"}, 10f));

            Add("Banking",
                Node("bk_r_fraud", "Antifraude por IA", "Reduz fraudes e eleva confiança.", 180000m, 14, new[]{"security","trust"}, 12f),
                Node("bk_r_cred", "Modelagem de crédito", "Diminui inadimplência e melhora oferta.", 200000m, 15, new[]{"credit_offer","compliance"}, 12f),
                Node("bk_r_comp", "Compliance automático", "Auditoria contínua contra multas.", 150000m, 12, new[]{"compliance","automation"}, 12f),
                Node("bk_r_app", "Core bancário cloud", "App rápido, estável e escalável.", 220000m, 16, new[]{"app_experience","automation"}, 10f),
                Node("bk_r_ux", "Atendimento omnicanal", "Sobe NPS e fidelização.", 110000m, 10, new[]{"customer_support","trust"}, 10f),
                Node("bk_r_fee", "Eficiência de tarifas", "Competitividade comercial sustentável.", 130000m, 11, new[]{"fees_competitiveness","credit_offer"}, 10f));

            Add("Retail",
                Node("rt_r_log", "Logística preditiva", "Encurta prazo de entrega e custo.", 120000m, 13, new[]{"logistics","customer_experience"}, 12f),
                Node("rt_r_sup", "Cadeia inteligente", "Reduz ruptura de estoque e perdas.", 110000m, 12, new[]{"supply_chain","assortment"}, 12f),
                Node("rt_r_ecom", "Omnichannel & App", "Conversão digital e experiência unificada.", 95000m, 11, new[]{"digital_presence","customer_experience"}, 10f),
                Node("rt_r_priv", "Marca própria", "Margem maior e diferenciação.", 130000m, 14, new[]{"brand","pricing"}, 12f),
                Node("rt_r_auto", "Automação de loja", "Self-checkout e operação enxuta.", 100000m, 12, new[]{"store_quality","pricing"}, 10f),
                Node("rt_r_fid", "Programa de fidelidade", "Retenção recorrente e ticket médio.", 75000m, 9, new[]{"brand","customer_experience"}, 10f));
        }

        private void Add(string sectorId, params ResearchNode[] nodes)
        {
            var list = new List<ResearchNode>();
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i].SectorId = sectorId;
                list.Add(nodes[i]);
            }
            _catalog[sectorId] = list;
        }

        private static ResearchNode Node(string id, string name, string desc, decimal cost, int days, string[] attrs, float bonus) =>
            new ResearchNode
            {
                Id = id,
                Name = name,
                Description = desc,
                Cost = Money.FromUnits(cost),
                Days = days,
                BonusAttributes = attrs,
                BonusAmount = bonus
            };

        public IReadOnlyList<ResearchNode> GetNodesForSector(string sectorId)
        {
            string key = sectorId == "Semiconductors" ? "Semiconductor" : (sectorId ?? "");
            return _catalog.TryGetValue(key, out var list) ? list : Array.Empty<ResearchNode>();
        }

        public ResearchState GetState(CompanyId companyId, string nodeId)
        {
            for (int i = 0; i < _states.Count; i++)
                if (_states[i].CompanyId == companyId.Value && _states[i].NodeId == nodeId)
                    return _states[i];
            return null;
        }

        public bool StartResearch(Company company, string nodeId)
        {
            if (company == null || string.IsNullOrWhiteSpace(nodeId)) return false;
            var node = FindNode(company.SectorId, nodeId);
            if (node == null) return false;
            var existing = GetState(company.Id, nodeId);
            if (existing != null) return false;
            if (node.Cost.Cents > 0 && company.Ledger.GetBalance("1000") < node.Cost) return false;

            long spent = 0L;
            if (node.Cost.Cents > 0)
            {
                company.Ledger.Post(company.FoundedDate, $"Pesquisa: {node.Name}", $"RND-{node.Id}",
                    new LedgerEntryLine("5400", node.Cost, Money.Zero, node.Name),
                    new LedgerEntryLine("1000", Money.Zero, node.Cost, "Caixa"));
                company.CashOnHand = company.Ledger.GetBalance("1000");
                spent = node.Cost.Cents;
            }

            _states.Add(new ResearchState
            {
                CompanyId = company.Id.Value,
                NodeId = node.Id,
                Status = ResearchStatus.InProgress,
                ElapsedDays = 0,
                Progress = 0f,
                SpentCents = spent
            });
            return true;
        }

        public List<ResearchNode> AdvanceDay(Company company, DateTime date, float rndEffectiveness, List<ProductInstance> products)
        {
            var completed = new List<ResearchNode>();
            if (company == null || company.Status == CompanyStatus.Bankrupt || company.Status == CompanyStatus.Closed)
                return completed;

            for (int i = 0; i < _states.Count; i++)
            {
                var st = _states[i];
                if (st.CompanyId != company.Id.Value || st.Status != ResearchStatus.InProgress) continue;
                var node = FindNode(company.SectorId, st.NodeId);
                if (node == null) continue;

                int days = Math.Max(1, node.Days);
                long baseDaily = node.Cost.Cents / days;
                long rem = node.Cost.Cents % days;
                long todayCents = st.ElapsedDays == days - 1 ? baseDaily + rem : baseDaily;
                if (st.SpentCents < node.Cost.Cents && todayCents > 0)
                {
                    Money daily = Money.FromCents(todayCents);
                    Money cash = company.Ledger.GetBalance("1000");
                    if (cash < daily) continue;
                    company.Ledger.Post(date, $"Pesquisa: {node.Name}", $"RND-{node.Id}",
                        new LedgerEntryLine("5400", daily, Money.Zero, node.Name),
                        new LedgerEntryLine("1000", Money.Zero, daily, "Caixa"));
                    company.CashOnHand = company.Ledger.GetBalance("1000");
                    st.SpentCents += todayCents;
                }

                st.ElapsedDays++;
                float speed = Math.Clamp(0.45f + (rndEffectiveness * 0.85f), 0.5f, 2.2f);
                st.Progress = Math.Clamp(st.Progress + (100f / days) * speed, 0f, 100f);

                if (st.Progress >= 100f || st.ElapsedDays >= days)
                {
                    st.Progress = 100f;
                    st.Status = ResearchStatus.Completed;
                    company.Reputation = Math.Clamp(company.Reputation + 2f, 0f, 100f);
                    for (int p = 0; p < products.Count; p++)
                    {
                        if (products[p].CompanyId != company.Id) continue;
                        ApplyNodeBonus(node, products[p]);
                    }
                    completed.Add(node);
                }
            }
            return completed;
        }

        public void ApplyCompletedBonuses(CompanyId companyId, ProductInstance product)
        {
            if (product == null) return;
            var nodes = GetNodesForSector(product.SectorId);
            for (int i = 0; i < nodes.Count; i++)
            {
                var st = GetState(companyId, nodes[i].Id);
                if (st != null && st.Status == ResearchStatus.Completed)
                    ApplyNodeBonus(nodes[i], product);
            }
        }

        private static void ApplyNodeBonus(ResearchNode node, ProductInstance product)
        {
            if (node?.BonusAttributes == null || product == null) return;
            for (int i = 0; i < node.BonusAttributes.Length; i++)
            {
                var attr = product.GetAttribute(node.BonusAttributes[i]);
                if (attr == null) continue;
                attr.Value = Math.Clamp(attr.Value + node.BonusAmount, 0f, 100f);
                attr.TargetValue = Math.Max(attr.TargetValue, attr.Value);
            }
            product.QualityScore = InvestmentEngine.ComputeQualityScore(product);
        }

        private ResearchNode FindNode(string sectorId, string nodeId)
        {
            var nodes = GetNodesForSector(sectorId);
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].Id == nodeId) return nodes[i];
            return null;
        }
    }
}
