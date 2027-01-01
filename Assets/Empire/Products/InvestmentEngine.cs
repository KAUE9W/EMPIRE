using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Sectors;

namespace Empire.Products
{
    /// <summary>
    /// Aplica investimentos a atributos de produto com retornos decrescentes,
    /// risco e dependência de orçamento/qualidade da equipe.
    /// </summary>
    public static class InvestmentEngine
    {
        public static void ApplyProgress(
            InvestmentOrder order,
            InvestmentDefinition definition,
            ProductInstance product,
            float teamEffectiveness,
            float infrastructureFactor,
            Random rng)
        {
            if (order == null || definition == null || product == null) return;
            if (order.Status != InvestmentOrderStatus.InProgress) return;

            order.ElapsedDays++;
            float planned = Math.Max(1, order.DeadlineDays);
            float baseDaily = 100f / planned;

            // Eficácia da equipe e infra modulam progresso.
            float effectiveness = Clamp(0.2f, 2.0f, (teamEffectiveness * 0.7f) + (infrastructureFactor * 0.3f));
            float daily = baseDaily * effectiveness;

            // Risco: chance de atraso/problema.
            if (rng != null && rng.NextDouble() < definition.Risk * 0.05)
            {
                daily *= 0.25f;
            }

            order.Progress = Clamp(0f, 100f, order.Progress + daily);

            if (order.ElapsedDays >= order.DeadlineDays || order.Progress >= 100f)
            {
                Finalize(order, definition, product, teamEffectiveness, infrastructureFactor, rng);
            }
        }

        private static void Finalize(
            InvestmentOrder order,
            InvestmentDefinition definition,
            ProductInstance product,
            float teamEffectiveness,
            float infrastructureFactor,
            Random rng)
        {
            order.Progress = 100f;

            float budgetRatio = definition.MaxCost.Cents <= 0
                ? 1f
                : Clamp(0.25f, 1.2f, (float)order.Budget.Cents / (float)definition.MaxCost.Cents);

            float executionQuality = Clamp(0.1f, 1.5f, (budgetRatio * 0.4f) + (teamEffectiveness * 0.35f) + (infrastructureFactor * 0.25f));

            // Falha possível em risco alto + execução ruim.
            float failureChance = definition.Risk * (1.2f - executionQuality);
            if (rng != null && rng.NextDouble() < Clamp(0f, 0.85f, failureChance))
            {
                order.Status = InvestmentOrderStatus.Failed;
                return;
            }

            for (int i = 0; i < definition.AffectedAttributes.Length; i++)
            {
                string attrId = definition.AffectedAttributes[i];
                ProductAttributeValue attr = product.GetAttribute(attrId);
                if (attr == null)
                {
                    attr = new ProductAttributeValue { AttributeId = attrId, Value = 20f, TargetValue = 20f };
                    product.Attributes.Add(attr);
                }

                // Retorno decrescente: quanto maior o valor atual, menor o ganho.
                float headroom = Math.Max(0f, 100f - attr.Value);
                float baseGain = 2f + (executionQuality * 8f); // 2..14
                float diminishing = 0.15f + (headroom / 100f) * 0.85f; // 0.15..1.0
                float gain = baseGain * diminishing;

                // Custo operacional: em alguns investimentos, melhora pode piorar custo/consumo.
                if (attrId == "operational_cost")
                {
                    // "menor=melhor" para custo: reduzir valor significa melhorar.
                    attr.Value = Clamp(0f, 100f, attr.Value - (gain * 0.6f));
                }
                else
                {
                    attr.Value = Clamp(0f, 100f, attr.Value + gain);
                }
            }

            product.QualityScore = ComputeQualityScore(product);
            order.Status = InvestmentOrderStatus.Completed;
        }

        public static float ComputeQualityScore(ProductInstance product)
        {
            if (product == null || product.Attributes.Count == 0) return 0f;

            float sum = 0f;
            float weightSum = 0f;
            for (int i = 0; i < product.Attributes.Count; i++)
            {
                ProductAttributeValue attr = product.Attributes[i];
                float weight = 1f;
                // custo operacional menor é melhor
                if (attr.AttributeId == "operational_cost")
                {
                    sum += (100f - attr.Value) * weight;
                }
                else
                {
                    sum += attr.Value * weight;
                }
                weightSum += weight;
            }

            return weightSum <= 0f ? 0f : sum / weightSum;
        }

        private static float Clamp(float min, float max, float value)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
