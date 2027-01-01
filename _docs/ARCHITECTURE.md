# EMPIRE — Arquitetura

## Princípios
- **Modular por domínio**: Core, Economy, Finance, Companies, Employees, Research, Products, Markets, AI, Persistence, World, UI, Interaction, Sectors.
- **Setores como plugins de conteúdo + lógica**: cada setor implementa `ISectorModule` e registra produtos, profissões, investimentos, pesquisas, regras de demanda e UI.
- **Economia sem MonoBehaviours por entidade**: simulação roda em estruturas de dados (listas/dicionários/arrays), tickada por `SimulationClock`.
- **Definição vs Estado**: ScriptableObjects = definições estáticas (setor, investimento, tech, cargo). Classes serializáveis POCO = estado da carreira.
- **Eventos de domínio**: `DomainEventBus` para desacoplar economia/UI/IA/notícias.
- **Determinismo pragmático**: decisões de IA com seed + pesos; sem dependência externa.

## Camadas
1. **Core**: clock, ids, eventos, service registry, Result/Guard, math helpers.
2. **Simulation**: economia, finanças, mercado, empresas, funcionários, projetos, pesquisa, IA.
3. **Presentation**: EmpireOS (UI), cenas 3D, interação first-person.
4. **Content**: ScriptableObjects por setor + assets.

## Namespaces / pastas
```
Assets/Empire/
  Core/            # clock, events, services, ids
  Economy/         # market, demand, inflation, pricing
  Finance/         # ledger, accounts, reports, transactions
  Companies/       # company, departments, orders, holdings
  Employees/       # employee, hiring, skills, market
  Products/        # product base, versions, quality
  Research/        # tech tree, unlocks
  AI/              # utility AI, competitor brain, memory
  Sectors/         # ISectorModule + 7 módulos
    AI/
    Automotive/
    Smartphone/
    GameDev/
    Semiconductor/
    Banking/
    Retail/
  Persistence/     # save/load, migration, integrity
  World/           # office, interaction, scene anchors
  UI/              # EmpireOS apps, widgets, charts
  Content/         # ScriptableObjects (definitions)
  Tests/           # EditMode/PlayMode
```

## Contratos chave
- `ISectorModule`: `SectorId`, `DisplayName`, `CreateStarterPackage()`, `GetInvestmentCatalog()`, `GetJobRoles()`, `GetProductFactory()`, `GetDemandModel()`, `GetTechTree()`, `RegisterApps(EmpireOS)`.
- `IProductDefinition` / `IProductInstance`: atributos específicos por setor, score calculado por fórmula explícita.
- `IInvestmentEffect`: aplica efeito em atributos de produto/empresa com custos/prazos/riscos.
- `IDemandModel`: avalia produto vs mercado (preço, qualidade, reputação, fit).
- `ICompetitorStrategy`: decisões por Utility AI com memória.

## Loop de simulação (tick)
- Clock emite `HourTick`, `DayTick`, `WeekTick`, `MonthTick`.
- Economia mensal/semanal: demanda, vendas, salários, custos, juros, impostos.
- Projetos/treinamentos: progresso diário.
- IA concorrente: avaliação semanal.
- Notícias: geradas por eventos reais do domínio.

## Persistência
- Save JSON versionado + checksum.
- Estado separado por: carreira, empresas, produtos, funcionários, projetos, mercado, IA, relógio.
- Migração por `SaveVersionMigrator`.

## UI
- EmpireOS como shell de apps (uGUI/TMP para beta, desacoplado por interfaces).
- Apps por setor registradas pelo módulo.
- Gráficos e tabelas alimentados por queries read-only ao estado.

## Performance
- Sem `GameObject` por empresa/consumidor.
- Simulação por lotes.
- Object pooling para UI lists/cards.
- Cenas 3D modulares carregadas por demanda.
- Profiling gates por fase (100/500/1k/5k/10k empresas).
