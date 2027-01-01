using System;
using System.Collections.Generic;
using Empire.Core;

namespace Empire.Products
{
    public enum ProductStatus
    {
        Planned,
        InDevelopment,
        Testing,
        Launched,
        Discontinued
    }

    [Serializable]
    public sealed class ProductAttributeValue
    {
        public string AttributeId;
        public float Value;
        public float TargetValue;
    }

    [Serializable]
    public sealed class ProductInstance
    {
        public ProductId Id = ProductId.New();
        public CompanyId CompanyId;
        public string SectorId;
        public string Name;
        public string Version;
        public ProductStatus Status = ProductStatus.Planned;
        public Money UnitPrice = Money.Zero;
        public Money MonthlyOperatingCost = Money.Zero;
        public int UnitsSoldTotal;
        public int UnitsSoldLastMonth;
        public float QualityScore;    // 0-100 derivado
        public float MarketFitScore;  // 0-100 derivado
        public DateTime CreatedAt;
        [NonSerialized] public GameProject Game;
        [NonSerialized] public AiProductProfile Ai;
        [NonSerialized] public SectorProductProfile SectorProfile;
        public string LaunchedAtIso = ""; // UTC ISO-8601
        public List<ProductAttributeValue> Attributes = new List<ProductAttributeValue>();

        public ProductAttributeValue GetAttribute(string attributeId)
        {
            for (int i = 0; i < Attributes.Count; i++)
            {
                if (Attributes[i].AttributeId == attributeId) return Attributes[i];
            }
            return null;
        }

        public void SetAttribute(string attributeId, float value)
        {
            ProductAttributeValue attr = GetAttribute(attributeId);
            if (attr == null)
            {
                attr = new ProductAttributeValue { AttributeId = attributeId, Value = value, TargetValue = value };
                Attributes.Add(attr);
            }
            else
            {
                attr.Value = value;
            }
        }

        public float ComputeAverageAttribute()
        {
            if (Attributes.Count == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < Attributes.Count; i++) sum += Attributes[i].Value;
            return sum / Attributes.Count;
        }
    }

    [Serializable]
    public sealed class ProjectWorkItem
    {
        public ProjectId Id = ProjectId.New();
        public CompanyId CompanyId;
        public string Name;
        public string SectorId;
        public string ProductId;
        public string DepartmentId;
        public ProjectStatus Status = ProjectStatus.Planned;
        public Money Budget = Money.Zero;
        public Money Spent = Money.Zero;
        public int DurationDays;
        public int ElapsedDays;
        public float Progress; // 0-100
        public float Risk;     // 0-1
        public float Quality;  // 0-100 resultado
        public List<string> ObjectiveIds = new List<string>();
        public List<string> AssignedEmployeeIds = new List<string>();
        public List<ProjectEventLog> Log = new List<ProjectEventLog>();
    }

    public enum ProjectStatus
    {
        Planned,
        InProgress,
        Paused,
        Blocked,
        Completed,
        Failed,
        Cancelled
    }

    [Serializable]
    public sealed class ProjectEventLog
    {
        public DateTime Date;
        public string Message;
    }

    [Serializable]
    public sealed class InvestmentOrder
    {
        public string Id = Guid.NewGuid().ToString("N");
        public CompanyId CompanyId;
        public string InvestmentDefinitionId;
        public string TargetProductId;
        public string DepartmentId;
        public Money Budget = Money.Zero;
        public int DeadlineDays;
        public int ElapsedDays;
        public float Progress;
        public InvestmentOrderStatus Status = InvestmentOrderStatus.Pending;
        public string RequestedBy; // player/ai/executive
        public string Notes;
    }

    public enum InvestmentOrderStatus
    {
        Pending,
        Approved,
        InProgress,
        Completed,
        Failed,
        Cancelled
    }
}

