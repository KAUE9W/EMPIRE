using System;
using Empire.Companies;

namespace Empire.Products
{
    /// <summary>
    /// Perfis realistas para os demais setores: Automotivo, Smartphones, Semicondutores,
    /// Banco Digital e Varejo (KPIs, multiplicadores de demanda/custo e risco de incidentes).
    /// </summary>
    [Serializable]
    public sealed class SectorProductProfile
    {
        public string SectorId = "";
        public int Incidents;
        public int Contracts; // frotas, operadoras, OEMs ou fidelização

        // Métricas numéricas reais derivadas dos atributos do produto
        public float PrimaryScore;   // NCAP★ / DXOMARK / Yield% / NPS / Entrega(dias)
        public float SecondaryScore; // Autonomia/km·l / Bateria(h) / Nó(nm) / Inadimplência% / Ruptura%
        public float RiskPercent;    // Risco mensal de recall / RMA / perda wafer / fraude / ruptura

        private static float Attr(ProductInstance p, string id, float fallback = 30f) =>
            p?.GetAttribute(id)?.Value ?? fallback;

        public void Evaluate(ProductInstance p, Company c)
        {
            if (p == null) return;
            SectorId = p.SectorId == "Semiconductors" ? "Semiconductor" : (p.SectorId ?? "");
            float rep = c != null ? c.Reputation : 50f;

            switch (SectorId)
            {
                case "Automotive":
                {
                    float safety = Attr(p, "safety");
                    float rel = Attr(p, "reliability");
                    float build = Attr(p, "build_quality");
                    float range = Attr(p, "range", 0f);
                    float fuel = Attr(p, "fuel_efficiency");
                    PrimaryScore = Math.Clamp(1f + (safety / 22f), 1f, 5f); // estrelas crash test
                    SecondaryScore = range >= 15f ? (180f + range * 4.5f) : (8f + fuel * 0.14f); // km EV ou km/l
                    RiskPercent = Math.Clamp(45f - ((rel * 0.25f) + (build * 0.20f)), 1f, 40f);
                    if (p.Status == ProductStatus.Launched && safety >= 50f && rel >= 45f)
                        Contracts = Math.Max(Contracts, (int)Math.Max(0f, (safety + rel - 85f) * 0.2f + rep / 30f));
                    break;
                }
                case "Smartphone":
                {
                    float cam = Attr(p, "camera");
                    float bat = Attr(p, "battery");
                    float build = Attr(p, "build_quality");
                    float dur = Attr(p, "durability");
                    float brand = Attr(p, "brand_appeal");
                    PrimaryScore = Math.Clamp(70f + (cam * 0.9f), 70f, 160f); // DXOMARK
                    SecondaryScore = Math.Clamp(5f + (bat * 0.13f), 5f, 20f); // horas de tela
                    RiskPercent = Math.Clamp(30f - ((build * 0.16f) + (dur * 0.14f)), 1f, 28f); // RMA %
                    if (p.Status == ProductStatus.Launched && brand >= 40f && build >= 45f)
                        Contracts = Math.Max(Contracts, (int)Math.Max(0f, (brand - 35f) * 0.15f + rep / 25f));
                    break;
                }
                case "Semiconductor":
                {
                    float node = Attr(p, "node");
                    float yield = Attr(p, "yield");
                    float therm = Attr(p, "thermals");
                    float eff = Attr(p, "efficiency");
                    PrimaryScore = Math.Clamp(yield, 10f, 99f); // Yield %
                    SecondaryScore = node >= 80f ? 2f : node >= 65f ? 3f : node >= 50f ? 5f : node >= 35f ? 7f : node >= 20f ? 14f : 28f; // nm
                    RiskPercent = Math.Clamp(100f - yield - (therm * 0.15f) - (eff * 0.05f), 2f, 60f);
                    if (p.Status == ProductStatus.Launched && yield >= 50f)
                        Contracts = Math.Max(Contracts, (int)Math.Max(0f, (yield - 45f) * 0.18f + rep / 30f));
                    break;
                }
                case "Banking":
                {
                    float sec = Attr(p, "security");
                    float comp = Attr(p, "compliance");
                    float app = Attr(p, "app_experience");
                    float sup = Attr(p, "customer_support");
                    float credit = Attr(p, "credit_offer");
                    PrimaryScore = Math.Clamp(((app + sup + sec) / 3f) * 1.6f - 60f, -60f, 95f); // NPS
                    SecondaryScore = Math.Clamp(14f - (comp * 0.08f) - (credit * 0.03f), 1.5f, 18f); // Inadimplência %
                    RiskPercent = Math.Clamp(32f - ((sec * 0.18f) + (comp * 0.14f)), 1f, 30f); // Fraude/Compliance %
                    if (p.Status == ProductStatus.Launched && PrimaryScore >= 20f && comp >= 45f)
                        Contracts = Math.Max(Contracts, (int)Math.Max(0f, PrimaryScore * 0.25f + rep / 25f));
                    break;
                }
                case "Retail":
                {
                    float log = Attr(p, "logistics");
                    float sup = Attr(p, "supply_chain");
                    float brand = Attr(p, "brand");
                    float store = Attr(p, "store_quality");
                    PrimaryScore = Math.Clamp(10f - (log * 0.085f), 0.5f, 12f); // Prazo entrega (dias)
                    SecondaryScore = Math.Clamp(40f - (sup * 0.34f), 2f, 40f); // Ruptura %
                    RiskPercent = SecondaryScore;
                    if (p.Status == ProductStatus.Launched && store >= 40f)
                        Contracts = Math.Max(Contracts, (int)Math.Max(0f, (brand + store - 65f) * 0.2f + rep / 25f));
                    break;
                }
            }
        }

        public float DemandMultiplier()
        {
            float contractBoost = Math.Min(0.45f, Contracts * 0.03f);
            float penalty = SectorId == "Retail" ? Math.Clamp(1f - (RiskPercent * 0.008f), 0.72f, 1f) : 1f;
            return (1f + contractBoost) * penalty;
        }

        public float OpsCostMultiplier()
        {
            return SectorId switch
            {
                "Automotive" => Math.Clamp(0.85f + (RiskPercent * 0.006f), 0.80f, 1.30f),
                "Smartphone" => Math.Clamp(0.85f + (RiskPercent * 0.008f), 0.80f, 1.35f),
                "Semiconductor" => Math.Clamp(1.45f - (PrimaryScore * 0.007f), 0.75f, 1.50f), // yield baixo = caro
                "Banking" => Math.Clamp(0.80f + (SecondaryScore * 0.025f), 0.75f, 1.45f), // inadimplência pesa
                "Retail" => Math.Clamp(0.88f + (RiskPercent * 0.005f), 0.82f, 1.25f),
                _ => 1f
            };
        }

        public string IncidentAlert(string productName)
        {
            return SectorId switch
            {
                "Automotive" => $"Recall técnico em {productName} (risco {RiskPercent:0.#}%).",
                "Smartphone" => $"Aumento de devoluções/RMA em {productName} ({RiskPercent:0.#}%).",
                "Semiconductor" => $"Crise de yield em {productName} (yield {PrimaryScore:0.#}%).",
                "Banking" => $"Alerta regulatório/fraude em {productName} ({RiskPercent:0.#}%).",
                "Retail" => $"Ruptura de estoque em {productName} ({RiskPercent:0.#}%).",
                _ => $"Incidente operacional em {productName}."
            };
        }

        public string SummaryLine()
        {
            return SectorId switch
            {
                "Automotive" => $"Auto  |  NCAP {PrimaryScore:0.0}★  •  Eficiência {SecondaryScore:0.0}  •  Recall {RiskPercent:0.#}%  •  Frotas: {Contracts}",
                "Smartphone" => $"Mobile  |  DXO {PrimaryScore:0}  •  Bateria {SecondaryScore:0.0}h  •  RMA {RiskPercent:0.#}%  •  Operadoras: {Contracts}",
                "Semiconductor" => $"Chips  |  {SecondaryScore:0}nm  •  Yield {PrimaryScore:0.#}%  •  Risco {RiskPercent:0.#}%  •  OEMs: {Contracts}",
                "Banking" => $"Banco  |  NPS {PrimaryScore:0}  •  Inadimpl. {SecondaryScore:0.#}%  •  Fraude {RiskPercent:0.#}%  •  Contratos: {Contracts}",
                "Retail" => $"Varejo  |  Entrega {PrimaryScore:0.0}d  •  Ruptura {SecondaryScore:0.#}%  •  Fidelidade: {Contracts}",
                _ => "Produtos"
            };
        }
    }
}
