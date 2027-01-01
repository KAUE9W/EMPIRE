using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;

namespace Empire.Sectors
{
    public enum SectorId
    {
        ArtificialIntelligence,
        Automotive,
        Smartphone,
        GameDevelopment,
        Semiconductor,
        Banking,
        Retail
    }

    [Serializable]
    public sealed class SectorDescriptor
    {
        public SectorId Id;
        public string Name;
        public string Description;
        public Money SuggestedMinCapital;
        public Money SuggestedMaxCapital;
        public string[] KeyRisks;
        public string[] KeyOpportunities;
    }

    [Serializable]
    public sealed class InvestmentDefinition
    {
        public string Id;
        public string Name;
        public string DepartmentId;
        public Money MinCost;
        public Money MaxCost;
        public int MinDays;
        public int MaxDays;
        public string[] RequiredRoles;
        public string[] RequiredTechIds;
        public string Goal;
        public float Risk; // 0-1
        public string[] AffectedAttributes;
        public string ExpectedBenefit;
    }

    [Serializable]
    public sealed class JobRoleDefinition
    {
        public string Id;
        public string Name;
        public string DepartmentId;
        public Money MinSalary;
        public Money MaxSalary;
        public string[] CoreSkills;
        public int Seniority; // 0=estagiario ... 5=elite
    }

    [Serializable]
    public sealed class ProductAttributeDefinition
    {
        public string Id;
        public string Name;
        public float MinValue;
        public float MaxValue;
        public float DefaultValue;
        public string Category;
    }

    public interface ISectorModule
    {
        SectorDescriptor Descriptor { get; }
        IReadOnlyList<InvestmentDefinition> Investments { get; }
        IReadOnlyList<JobRoleDefinition> Roles { get; }
        IReadOnlyList<ProductAttributeDefinition> ProductAttributes { get; }
        Company CreateStarterCompany(string name, string country, string city, DateTime foundedDate, Money initialCapital);
    }

    public sealed class SectorRegistry
    {
        private readonly Dictionary<SectorId, ISectorModule> _modules = new Dictionary<SectorId, ISectorModule>();

        public void Register(ISectorModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            _modules[module.Descriptor.Id] = module;
        }

        public ISectorModule Get(SectorId id)
        {
            if (_modules.TryGetValue(id, out ISectorModule module)) return module;
            throw new InvalidOperationException($"Setor não registrado: {id}");
        }

        public bool TryGet(SectorId id, out ISectorModule module) => _modules.TryGetValue(id, out module);

        public IReadOnlyCollection<ISectorModule> All => _modules.Values;

        public void RegisterDefaults()
        {
            Register(new ArtificialIntelligence.AiSectorModule());
            Register(new Automotive.AutomotiveSectorModule());
            Register(new Smartphone.SmartphoneSectorModule());
            Register(new GameDevelopment.GameDevSectorModule());
            Register(new Semiconductor.SemiconductorSectorModule());
            Register(new Banking.BankingSectorModule());
            Register(new Retail.RetailSectorModule());
        }
    }
}
