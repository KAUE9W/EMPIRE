using System;
using System.Collections.Generic;
using UnityEngine;
using Empire.Core;
using Empire.Sectors;
using Empire.Companies;
using Empire.Products;
using Empire.Persistence;
using Empire.Employees;
using Empire.Economy;
using Empire.AI;

namespace Empire.World
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<GameBootstrap>() != null) return;
            GameObject go = new GameObject("EMPIRE_Bootstrap");
            DontDestroyOnLoad(go);
            go.AddComponent<GameBootstrap>();
        }

        public SimulationClock Clock { get; private set; }
        public ServiceRegistry Services { get; private set; }
        public SectorRegistry Sectors { get; private set; }
        public SimulationController Simulation { get; private set; }
        public Company PlayerCompany { get; private set; }
        public string LastSaveMessage { get; private set; } = "";
        public NewsFeed News { get; private set; }
        public CompetitorAiSystem Competitors { get; private set; }

        // Seleção de contexto (UI/debug)
        public int SelectedProductIndex { get; private set; }
        public int SelectedInvestmentIndex { get; private set; }

        /// <summary>Compat: produto "principal" selecionado.</summary>
        public ProductInstance DemoAiProduct
        {
            get => SelectedProduct;
            private set => SelectProductById(value != null ? value.Id.Value : null);
        }

        public ProductInstance SelectedProduct
        {
            get
            {
                List<ProductInstance> list = GetPlayerProducts();
                if (list.Count == 0) return null;
                if (SelectedProductIndex < 0 || SelectedProductIndex >= list.Count) SelectedProductIndex = 0;
                return list[SelectedProductIndex];
            }
        }

        public InvestmentDefinition SelectedInvestment
        {
            get
            {
                IReadOnlyList<InvestmentDefinition> list = GetCurrentSectorInvestments();
                if (list == null || list.Count == 0) return null;
                if (SelectedInvestmentIndex < 0 || SelectedInvestmentIndex >= list.Count) SelectedInvestmentIndex = 0;
                return list[SelectedInvestmentIndex];
            }
        }

        private DomainEventBus _eventBus;
        private float _accum;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Clock = new SimulationClock(2026, 1, 1, 8) { RealSecondsPerGameHour = 1.5f };
            Clock.SetSpeed(SimulationSpeed.Normal);
            Services = new ServiceRegistry();
            _eventBus = new DomainEventBus();
            Sectors = new SectorRegistry();
            Sectors.RegisterDefaults();

            Simulation = new SimulationController(Sectors, _eventBus, seed: 20270101);
            News = new NewsFeed();
            Competitors = new CompetitorAiSystem(seed: 20270101);
            Services.Register(Clock);
            Services.Register(Sectors);
            Services.Register(Simulation);
            Services.Register(_eventBus);
            Services.Register(News);
            Services.Register(Competitors);

            Clock.Pause();
            Clock.DayTick += OnDayTick;
            Clock.MonthTick += OnMonthTick;
            _eventBus.Subscribe<ProjectCompletedEvent>(OnProjectCompleted);
            _eventBus.Subscribe<CompanyBankruptEvent>(OnCompanyBankrupt);
            _eventBus.Subscribe<ProductLaunchedEvent>(OnProductLaunched);

        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Clock != null)
            {
                Clock.DayTick -= OnDayTick;
                Clock.MonthTick -= OnMonthTick;
            }
        }

        private void Update()
        {
            if (Clock == null || HandleMenus()) return;
            Clock.Update(Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.Space)) Clock.TogglePause();
            if (Input.GetKeyDown(KeyCode.Alpha1)) Clock.SetSpeed(SimulationSpeed.Paused);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Clock.SetSpeed(SimulationSpeed.Normal);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Clock.SetSpeed(SimulationSpeed.Fast2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) Clock.SetSpeed(SimulationSpeed.Fast5);
            if (Input.GetKeyDown(KeyCode.Alpha5)) Clock.SetSpeed(SimulationSpeed.Fast10);
            if (Input.GetKeyDown(KeyCode.PageDown)) Clock.AdvanceDays(1);
            if (Input.GetKeyDown(KeyCode.PageUp)) Clock.AdvanceWeeks(1);
            if (Input.GetKeyDown(KeyCode.H)) OpenHiring();
            if (Input.GetKeyDown(KeyCode.J)) DebugFireLast();
            if (Input.GetKeyDown(KeyCode.O)) DebugIssueOrder();
            if (Input.GetKeyDown(KeyCode.K)) DebugIssueDepartmentOrder();
            if (Input.GetKeyDown(KeyCode.U)) DebugAdjustPrice(1.10f);
            if (Input.GetKeyDown(KeyCode.I)) DebugAdjustPrice(0.90f);
            if (Input.GetKeyDown(KeyCode.N)) OpenStudio();
            if (Input.GetKeyDown(KeyCode.LeftBracket)) CycleProduct(-1);
            if (Input.GetKeyDown(KeyCode.RightBracket)) CycleProduct(1);
            if (Input.GetKeyDown(KeyCode.Comma)) CycleInvestment(-1);
            if (Input.GetKeyDown(KeyCode.Period)) CycleInvestment(1);
            if (Input.GetKeyDown(KeyCode.F5)) QuickSave();
            if (Input.GetKeyDown(KeyCode.F9)) QuickLoad();

            _accum += Time.unscaledDeltaTime;
            if (_accum >= 5f)
            {
                _accum = 0f;
                if (PlayerCompany != null)
                {
                    Debug.Log($"[EMPIRE] {Clock.CurrentDate:yyyy-MM-dd} | Caixa: {PlayerCompany.CashOnHand} | Receita mês: {PlayerCompany.MonthlyRevenue} | Risco: {PlayerCompany.Risk.BankruptcyRisk:0.0}% | Funcionarios: {PlayerCompany.EmployeeIds.Count}");
                }
            }
        }

        public List<ProductInstance> GetPlayerProducts()
        {
            var list = new List<ProductInstance>();
            if (Simulation == null || PlayerCompany == null) return list;
            for (int i = 0; i < Simulation.Products.Count; i++)
            {
                ProductInstance p = Simulation.Products[i];
                if (p.CompanyId == PlayerCompany.Id) list.Add(p);
            }
            return list;
        }

        public IReadOnlyList<InvestmentDefinition> GetCurrentSectorInvestments()
        {
            if (PlayerCompany == null || Sectors == null) return Array.Empty<InvestmentDefinition>();
            if (!Enum.TryParse(PlayerCompany.SectorId, out SectorId sid)) return Array.Empty<InvestmentDefinition>();
            if (!Sectors.TryGet(sid, out ISectorModule module) || module.Investments == null) return Array.Empty<InvestmentDefinition>();
            return module.Investments;
        }

        public ISectorModule GetCurrentSectorModule()
        {
            if (PlayerCompany == null || Sectors == null) return null;
            if (!Enum.TryParse(PlayerCompany.SectorId, out SectorId sid)) return null;
            Sectors.TryGet(sid, out ISectorModule module);
            return module;
        }

        public void SelectProductById(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId)) return;
            List<ProductInstance> list = GetPlayerProducts();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id.Value == productId) { SelectedProductIndex = i; return; }
            }
        }

        public void CycleProduct(int direction)
        {
            List<ProductInstance> list = GetPlayerProducts();
            if (list.Count == 0) { LastSaveMessage = "Nenhum produto para selecionar."; return; }
            int count = list.Count;
            SelectedProductIndex = ((SelectedProductIndex + direction) % count + count) % count;
            ProductInstance p = list[SelectedProductIndex];
            LastSaveMessage = $"Produto selecionado: {p.Name} ({SelectedProductIndex + 1}/{count})";
        }

        public void CycleInvestment(int direction)
        {
            IReadOnlyList<InvestmentDefinition> list = GetCurrentSectorInvestments();
            if (list == null || list.Count == 0) { LastSaveMessage = "Setor sem investimentos."; return; }
            int count = list.Count;
            SelectedInvestmentIndex = ((SelectedInvestmentIndex + direction) % count + count) % count;
            InvestmentDefinition inv = list[SelectedInvestmentIndex];
            LastSaveMessage = $"Investimento selecionado: {inv.Name} ({inv.DepartmentId})";
        }

        public void DebugFireLast()
        {
            if (PlayerCompany == null || Simulation == null) return;
            var employees = Simulation.GetEmployees(PlayerCompany.Id);
            if (employees.Count == 0)
            {
                LastSaveMessage = "Nenhum funcionario para demitir.";
                return;
            }
            Employee e = employees[employees.Count - 1];
            Simulation.FireEmployee(PlayerCompany, e.Id.Value);
            LastSaveMessage = $"Demitido: {e.Name}";
            Debug.Log("[EMPIRE] " + LastSaveMessage);
        }

        public void DebugIssueOrder()
        {
            // Ordem contextual: usa investimento selecionado do setor e aplica no produto selecionado.
            DebugIssueSelectedInvestment();
        }

        public void DebugIssueSelectedInvestment()
        {
            if (PlayerCompany == null || Simulation == null || SelectedProduct == null)
            {
                LastSaveMessage = "Selecione uma empresa/produto antes de investir.";
                return;
            }
            InvestmentDefinition inv = SelectedInvestment;
            if (inv == null)
            {
                LastSaveMessage = "Sem investimento selecionado para o setor.";
                return;
            }

            try
            {
                Money budget = SuggestInvestmentBudget(inv);
                int deadline = SuggestInvestmentDeadline(inv);
                InvestmentOrder order = Simulation.QueueInvestment(PlayerCompany, SelectedProduct, inv.Id, budget, deadline);
                ApplyInvestmentTargets(SelectedProduct, inv);
                LastSaveMessage = $"Investimento: {inv.Name} -> {SelectedProduct.Name} ({budget.ToRawString()}, {deadline}d)";
                Debug.Log("[EMPIRE] " + LastSaveMessage);
            }
            catch (Exception ex)
            {
                LastSaveMessage = "Falha ao investir: " + ex.Message;
                Debug.LogWarning("[EMPIRE] " + LastSaveMessage);
            }
        }

        public void DebugIssueOrderForAttribute(string attributeId)
        {
            if (PlayerCompany == null || Simulation == null || SelectedProduct == null || string.IsNullOrWhiteSpace(attributeId))
            {
                LastSaveMessage = "Atributo/produto invǭlido para ordem.";
                return;
            }
            try
            {
                InvestmentOrder order = Simulation.IssueOrder(PlayerCompany, SelectedProduct, attributeId, 8f, SuggestAttributeBudget(PlayerCompany.SectorId), 20, "CEO");
                LastSaveMessage = $"Ordem: {attributeId} -> {SelectedProduct.Name} ({order.InvestmentDefinitionId})";
                Debug.Log("[EMPIRE] " + LastSaveMessage);
            }
            catch (Exception ex)
            {
                LastSaveMessage = "Falha na ordem por atributo: " + ex.Message;
                Debug.LogWarning("[EMPIRE] " + LastSaveMessage);
            }
        }

        public void DebugIssueDepartmentOrder()
        {
            if (PlayerCompany == null || Simulation == null) return;
            string dept = SelectedInvestment != null ? SelectedInvestment.DepartmentId : "operations";
            string name = dept switch
            {
                "ai_research" or "research" => "Pesquisa aplicada",
                "ai_platform" or "engineering" => "Melhoria de plataforma",
                "marketing" => "Campanha de mercado",
                "operations" => "Eficiência operacional",
                "quality" => "Programa de qualidade",
                "finance" => "Revisão financeira",
                "hr" => "Treinamento de equipe",
                "sales" => "Aceleração comercial",
                _ => "Projeto de " + dept
            };
            ProjectWorkItem project = Simulation.IssueDepartmentOrder(PlayerCompany, name, dept, SuggestDepartmentBudget(PlayerCompany.SectorId), 10, "COO");
            LastSaveMessage = $"Ordem depto: {project.Name} ({dept})";
            Debug.Log("[EMPIRE] " + LastSaveMessage);
        }

        public void DebugAdjustPrice(float factor)
        {
            ProductInstance product = SelectedProduct;
            if (product == null) { LastSaveMessage = "Nenhum produto selecionado."; return; }
            if (product.Game?.Model==1) { LastSaveMessage="Jogo gratuito com itens cosméticos."; return; }
            long cents = (long)Math.Max(100, product.UnitPrice.Cents * factor);
            product.UnitPrice = Money.FromCents(cents);
            LastSaveMessage = $"Preço: {product.Name} -> {product.UnitPrice.ToRawString()}";
            Debug.Log("[EMPIRE] " + LastSaveMessage);
        }

        private void SyncSelectionToExistingProducts()
        {
            List<ProductInstance> list = GetPlayerProducts();
            if (list.Count == 0) { SelectedProductIndex = 0; return; }
            if (SelectedProductIndex < 0 || SelectedProductIndex >= list.Count) SelectedProductIndex = 0;
        }

        private string PickDefaultAttributeForCompany(Company company, ProductInstance product)
        {
            if (product != null && product.Attributes.Count > 0)
            {
                // Prefer an attribute that has an investment affecting it.
                if (Enum.TryParse(company.SectorId, out SectorId sid) && Sectors.TryGet(sid, out ISectorModule module))
                {
                    for (int i = 0; i < module.Investments.Count && i < 10; i++)
                    {
                        var inv = module.Investments[i];
                        if (inv.AffectedAttributes == null) continue;
                        for (int a = 0; a < inv.AffectedAttributes.Length; a++)
                        {
                            string attr = inv.AffectedAttributes[a];
                            if (product.GetAttribute(attr) != null) return attr;
                        }
                    }
                }
                return product.Attributes[0].AttributeId;
            }
            return "quality";
        }

        private static void ApplyInvestmentTargets(ProductInstance product, InvestmentDefinition inv)
        {
            if (product == null || inv?.AffectedAttributes == null) return;
            for (int i = 0; i < inv.AffectedAttributes.Length; i++)
            {
                ProductAttributeValue attr = product.GetAttribute(inv.AffectedAttributes[i]);
                if (attr == null) continue;
                float delta = 6f;
                if (inv.Risk >= 0.3f) delta = 8f;
                if (inv.Risk <= 0.1f) delta = 5f;
                attr.TargetValue = Math.Min(100f, Math.Max(attr.TargetValue, attr.Value + delta));
            }
        }

        private static Money SuggestInvestmentBudget(InvestmentDefinition inv)
        {
            if (inv == null) return Money.FromUnits(50000m);
            long min = inv.MinCost.Cents;
            long max = inv.MaxCost.Cents;
            long suggested = min + (long)((max - min) * 0.18);
            if (suggested < min) suggested = min;
            if (suggested > max) suggested = max;
            // keep budgets playable in early game
            long cap = Money.FromUnits(500000m).Cents;
            if (suggested > cap) suggested = cap;
            if (suggested < min) suggested = min;
            return Money.FromCents(Math.Max(min, suggested));
        }

        private static int SuggestInvestmentDeadline(InvestmentDefinition inv)
        {
            if (inv == null) return 20;
            int d = (inv.MinDays + inv.MaxDays) / 3;
            if (d < inv.MinDays) d = inv.MinDays;
            if (d > inv.MaxDays) d = inv.MaxDays;
            return Math.Max(5, d);
        }

        private static Money SuggestDepartmentBudget(string sectorId)
        {
            return sectorId switch
            {
                "Automotive" => Money.FromUnits(120000m),
                "Semiconductor" => Money.FromUnits(120000m),
                "Smartphone" => Money.FromUnits(80000m),
                "Banking" => Money.FromUnits(60000m),
                "Retail" => Money.FromUnits(40000m),
                "GameDevelopment" => Money.FromUnits(35000m),
                _ => Money.FromUnits(30000m)
            };
        }

        private static Money SuggestAttributeBudget(string sectorId)
        {
            return sectorId switch
            {
                "Automotive" => Money.FromUnits(120000m),
                "Semiconductor" => Money.FromUnits(150000m),
                "Smartphone" => Money.FromUnits(90000m),
                "Banking" => Money.FromUnits(70000m),
                "Retail" => Money.FromUnits(50000m),
                "GameDevelopment" => Money.FromUnits(45000m),
                _ => Money.FromUnits(50000m)
            };
        }

        private static string GetSectorProductBaseName(string sectorId)
        {
            return sectorId switch
            {
                "ArtificialIntelligence" => "Astra LLM",
                "Automotive" => "Astra Car",
                "Smartphone" => "Astra Phone",
                "GameDevelopment" => "Astra Game",
                "Semiconductor" => "Astra Chip",
                "Banking" => "Astra Conta",
                "Retail" => "Astra Loja",
                _ => "Produto"
            };
        }

        private static decimal GetSectorDefaultPrice(string sectorId)
        {
            return sectorId switch
            {
                "ArtificialIntelligence" => 49m,
                "Automotive" => 90000m,
                "Smartphone" => 2499m,
                "GameDevelopment" => 119m,
                "Semiconductor" => 2500m,
                "Banking" => 29m,
                "Retail" => 79m,
                _ => 99m
            };
        }

        private static decimal GetSectorStarterCapital(SectorId sectorId)
        {
            return sectorId switch
            {
                SectorId.ArtificialIntelligence => 1000000m,
                SectorId.Automotive => 5000000m,
                SectorId.Smartphone => 2000000m,
                SectorId.GameDevelopment => 500000m,
                SectorId.Semiconductor => 8000000m,
                SectorId.Banking => 3000000m,
                SectorId.Retail => 800000m,
                _ => 1000000m
            };
        }

        public void QuickSave(string slot = "slot1")
        {
            try
            {
                if (InSetup) return;
                Career.CompanyId = PlayerCompany.Id.Value;
                SaveGameDto dto = SaveService.BuildSave(Simulation, Clock, Career, News);
                SaveService.WriteToDisk(dto, slot);
                LastSaveMessage = $"Salvo em {slot} ({DateTime.Now:HH:mm:ss})";
                Debug.Log("[EMPIRE] " + LastSaveMessage);
            }
            catch (Exception ex)
            {
                LastSaveMessage = "Erro ao salvar: " + ex.Message;
                Debug.LogWarning("[EMPIRE] " + LastSaveMessage);
            }
        }

        public void QuickLoad(string slot = "slot1")
        {
            try
            {
                var dto = SaveService.ReadFromDisk(slot, out bool backup);
                var owner = dto.Companies.Find(c => c.IsPlayerControlled && c.Id == dto.Career?.CompanyId)
                    ?? dto.Companies.Find(c => c.IsPlayerControlled);
                if (owner == null) throw new InvalidOperationException("Nenhuma empresa do jogador neste arquivo.");
                SaveService.ApplyToSimulation(dto, Simulation, Clock, News);
                PlayerCompany = Simulation.FindCompany(new CompanyId(owner.Id));
                Career = dto.Career ?? new CareerState();
                Career.CompanyId = owner.Id;
                _setup = false;
                SelectedProductIndex = 0;
                SelectedInvestmentIndex = 0;
                SyncSelectionToExistingProducts();

                if (PlayerCompany != null) Services.Register(PlayerCompany);
                LastSaveMessage = backup ? "Backup recuperado de " + slot : $"Carregado {slot} ({DateTime.Now:HH:mm:ss})";
                Debug.Log("[EMPIRE] " + LastSaveMessage);
            }
            catch (Exception ex)
            {
                LastSaveMessage = "Erro ao carregar: " + ex.Message;
                Debug.LogWarning("[EMPIRE] " + LastSaveMessage);
            }
        }

        private void OnDayTick(int totalDaysElapsed)
        {
            Simulation.ProcessDay(Clock.CurrentDate);
            if (Clock.DayOfMonth == 1) QuickSave("autosave");
        }

        private void OnMonthTick(int month, int year)
        {
            Simulation.ProcessMonth(Clock.CurrentDate);
            Competitors?.ProcessMonth(Simulation, News, Clock.CurrentDate);
            if (PlayerCompany != null)
            {
                News?.Add(Clock.CurrentDate, "mercado", "Fechamento mensal",
                    $"{Clock.CurrentDate:yyyy-MM}: receita {PlayerCompany.MonthlyRevenue.ToRawString()} | despesa {PlayerCompany.MonthlyExpenses.ToRawString()} | caixa {PlayerCompany.CashOnHand.ToRawString()}",
                    PlayerCompany.Id.Value);
                Debug.Log($"[EMPIRE] Mes fechado: {Clock.CurrentDate:yyyy-MM} | Caixa: {PlayerCompany.CashOnHand} | Receita: {PlayerCompany.MonthlyRevenue} | Despesa: {PlayerCompany.MonthlyExpenses}");
            }


        }

        private void OnProjectCompleted(ProjectCompletedEvent evt)
        {
            News?.Add(evt.OccurredAt.DateTime, "projeto", evt.Success ? "Projeto concluído" : "Projeto falhou",
                $"{evt.ProjectName} ({(evt.Success ? "sucesso" : "falha")})", evt.CompanyId.Value);
            Debug.Log($"[EMPIRE] Projeto concluído: {evt.ProjectName} | Sucesso: {evt.Success}");
        }

        private void OnCompanyBankrupt(CompanyBankruptEvent evt)
        {
            News?.Add(evt.OccurredAt.DateTime, "risco", "Empresa em falência", $"{evt.CompanyName}: {evt.Reason}", evt.CompanyId.Value);
            Debug.LogWarning($"[EMPIRE] FALÊNCIA: {evt.CompanyName} | Motivo: {evt.Reason}");
        }

        private void OnProductLaunched(ProductLaunchedEvent evt)
        {
            string companyName = Simulation?.FindCompany(evt.CompanyId)?.Name ?? "Empresa";
            News?.Add(evt.OccurredAt.DateTime, "produto", $"Produto lançado: {evt.ProductName}", $"{companyName} lançou {evt.ProductName} ({evt.SectorId}).", evt.CompanyId.Value);
        }
    }
}
