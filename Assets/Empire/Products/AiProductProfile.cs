using System;
using Empire.Companies;

namespace Empire.Products
{
    /// <summary>
    /// Perfil realista de produto/modelo de IA: benchmarks, latência, custo por 1M tokens,
    /// alucinação, risco de incidente de segurança e contratos B2B/API.
    /// </summary>
    [Serializable]
    public sealed class AiProductProfile
    {
        public static readonly string[] Modes = { "Assinatura", "API por Token", "Enterprise B2B" };
        public static readonly int[] ParamOptions = { 7, 32, 70, 405 };
        public static readonly int[] ContextOptions = { 32, 128, 200, 1000 };

        public int ParamsBillions = 32;
        public int ContextK = 128;
        public int Mode; // 0 = Assinatura, 1 = API por Token, 2 = Enterprise B2B
        public int ApiContracts;
        public int SafetyIncidents;

        public float Mmlu;              // 0-100
        public float HumanEval;         // 0-100
        public float Gsm8k;             // 0-100
        public float HallucinationRate; // 0-100% (menor = melhor)
        public float LatencyMs;         // ms médios por resposta
        public float CostPer1MTokens;   // R$ por 1M tokens de inferência

        public string TierLabel => Mmlu >= 82f ? "Frontier" : Mmlu >= 66f ? "Pro" : Mmlu >= 48f ? "Fast" : "Base";

        private static float Attr(ProductInstance p, string id, float fallback = 30f) =>
            p?.GetAttribute(id)?.Value ?? fallback;

        public void Evaluate(ProductInstance p, Company c)
        {
            if (p == null) return;
            float reasoning = Attr(p, "reasoning");
            float math = Attr(p, "math");
            float coding = Attr(p, "coding");
            float knowledge = Attr(p, "knowledge");
            float factual = Attr(p, "factual_accuracy");
            float safety = Attr(p, "safety");
            float reliability = Attr(p, "reliability");
            float speed = Attr(p, "speed");
            float efficiency = Attr(p, "efficiency");
            float opCost = Attr(p, "operational_cost", 50f);
            float toolUse = Attr(p, "tool_use", 10f);
            float ctx = Attr(p, "context_memory", 25f);

            float sizeBonus = ParamsBillions >= 400 ? 10f : ParamsBillions >= 70 ? 6f : ParamsBillions >= 32 ? 3f : 0f;
            ContextK = ctx >= 75f ? 1000 : ctx >= 55f ? 200 : ctx >= 35f ? 128 : 32;

            Mmlu = Math.Clamp((knowledge * 0.45f) + (reasoning * 0.35f) + (factual * 0.20f) + sizeBonus, 10f, 99f);
            HumanEval = Math.Clamp((coding * 0.65f) + (reasoning * 0.20f) + (toolUse * 0.15f) + (sizeBonus * 0.5f), 5f, 99f);
            Gsm8k = Math.Clamp((math * 0.55f) + (reasoning * 0.45f) + (sizeBonus * 0.6f), 5f, 99f);

            float safetyCore = (safety * 0.45f) + (factual * 0.35f) + (reliability * 0.20f);
            HallucinationRate = Math.Clamp(60f - (safetyCore * 0.58f), 1.5f, 55f);

            float sizeLatency = ParamsBillions >= 400 ? 950f : ParamsBillions >= 70 ? 480f : ParamsBillions >= 32 ? 260f : 110f;
            float speedFactor = 1.45f - ((speed * 0.006f) + (efficiency * 0.004f));
            LatencyMs = Math.Clamp(sizeLatency * Math.Max(0.45f, speedFactor), 45f, 3500f);

            float baseCost = ParamsBillions >= 400 ? 42f : ParamsBillions >= 70 ? 18f : ParamsBillions >= 32 ? 8f : 2.5f;
            float effDiscount = 1.35f - (efficiency * 0.006f) - ((100f - opCost) * 0.004f);
            CostPer1MTokens = Math.Clamp(baseCost * Math.Max(0.35f, effDiscount), 0.8f, 90f);

            // Contratos B2B/API crescem orgânica e realisticamente com reputação se benchmarks forem bons.
            if (p.Status == ProductStatus.Launched && c != null && Mode >= 1 && Mmlu >= 55f && safety >= 45f)
            {
                int targetFloor = (int)Math.Max(0f, (Mmlu - 50f) * 0.25f + (c.Reputation / 25f));
                if (ApiContracts < targetFloor) ApiContracts++;
            }
        }

        public float ApiRevenueMultiplier()
        {
            float modeFactor = Mode == 2 ? 1.35f : Mode == 1 ? 1.15f : 1.0f;
            float contractBoost = Math.Min(0.80f, ApiContracts * 0.04f);
            float benchmarkBoost = Mmlu >= 75f ? 1.18f : Mmlu >= 60f ? 1.06f : 1.0f;
            return modeFactor * (1f + contractBoost) * benchmarkBoost;
        }
    }
}
