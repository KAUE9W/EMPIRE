# PROJECT_STATE - EMPIRE

## Carreira e empresa

O jogador começa sem empresa pronta. Sete setores têm catálogos, cargos e rivais. O EmpireOS inclui gestão, operações e risco. As telas usam dados da simulação. Ver [controles](HANDOFF.md) e [resultados](TEST_RESULTS.md).

## Ainda fora da beta completa

Os setores compartilham o estúdio. Faltam os fluxos específicos de treino e benchmarks de IA, engenharia e testes de veículos e cadeias próprias dos demais setores. Também faltam pesquisa completa, contratos entre empresas, leilões, aquisições, holdings, executivos, IA adaptativa, crises macroeconômicas, simulação de juros e garantias pessoais, aparência, animações de interação, múltiplos slots manuais, áudio e testes de escala. A porta é decorativa. Ver [especificação](ESPECIFICACAO.md).

## Histórico anterior

## Status
- Data: 2027-01-01
- Fase atual: **Slice jogável multi-setor (beta técnica)** — simulação + EmpireOS + escritório 3D + 7 setores registrados
- Build jogável: **build Windows x64 existente** em `Builds\Windows\Empire.exe` (+ bootstrap runtime no Editor)

## O que existe
- Projeto Unity `EMPIRE/` (6000.7.1f1, URP 3D, `--no-cloud`).
- Pacotes: Pipeline 1.2.0, Cinemachine 3.1.8, Input System 1.19.0, Test Framework 1.4.6.
- Fundação C# em `Assets/Empire/`:
  - `Core`: Money (centavos), Ids, DomainEventBus, SimulationClock (calendário 30d/mês), ServiceRegistry.
  - `Finance`: Ledger double-entry (validação, snapshot, rebuild de journal).
  - `Companies`: Company, RiskProfile, BankruptcySystem, SimulationController (dia/mês, ordens, projetos, RH, risco, cleanup de IDs).
  - `Products`: ProductInstance, ProjectWorkItem, InvestmentOrder, InvestmentEngine, ProjectSimulator.
  - `Economy`: MarketSimulator (demanda/preço/qualidade/reputação/capacidade por setor) + NewsFeed.
  - `Employees`: Employee + EmployeeService (hire/fire/salário/folha/efetividade por depto).
  - `Sectors`: `SectorRegistry` + 7 módulos: **AI, Automotive, Smartphone, GameDev, Semiconductor, Banking, Retail** (atributos/investimentos/cargos/descritivos próprios).
  - `AI`: CompetitorAiSystem (NovaMind AI + reação mensal simples).
  - `Persistence`: SaveService v3 (JSON + checksum + .bak + atomic apply; clock/career/companies/products/investments/projects/employees/news).
  - `World`: GameBootstrap (auto-cria runtime, empresa demo AI, concorrente, autosave mensal, controles debug) + OfficeSceneBuilder + SimpleFirstPersonController + ComputerTerminal.
  - `UI`: EmpireDebugHUD (legado) + EmpireOSController (dashboard dark com abas Dashboard/Financeiro/Produtos/Investimentos/RH/Risco e ações).
  - `Scenes`: `OfficeScene.unity` (cópia base de SampleScene; runtime builder monta escritório/jogador).
  - `Tests/EditMode`: 25 testes passando.

## Slice jogável atual
- Empresa player default: Astra Intelligence (R$ 1.000.000 inicial, BR).
- Produto: Astra LLM 1.0 lançado (R$49/mês) + investimentos/ordens iniciais.
- Concorrente: NovaMind AI com produto/staff/investimento.
- Controles: Space pausa, 1-4 velocidade, D/W avança tempo, H contrata, J demite, O ordem produto, K ordem depto, U/I preço, N novo produto, M troca setor demo, F5 salva, F9 carrega, E usa computador, Tab abre/fecha OS.
- Simulação: vendas mensais, OPEX/folha, risco/falência, eventos/notícias, autosave mensal.

## Limitações conhecidas
- "7 setores beta" está coberto em **módulos/simulação/mercado/registro/teste**; faltam slices profundos por setor (fluxos/UI específicos, ex.: projeto de veículo, live ops de game, compliance bancário, supply chain de varejo).
- EmpireOS ainda não tem criação completa de empresa/produto por formulário; usa ações debug.
- Save não persiste estado completo de IA/decisões/carreira avançada/configurações.
- Sem build Windows/profile; sem áudio; sem conteúdo 3D final.
- Warnings Unity existentes (depreciação FindObjectOfType no debug HUD, warning de serialização de DateTime? em ProductInstance).

## Próximo corte (prioridade)
1. Aprofundar AI e Automotive (fluxos setoriais reais: produto/projeto/lançamento/pricing/produção).
2. EmpireOS v0.2 (seleção/criação de produto e ordens com contexto do setor, visual mais próximo da referência).
3. Concorrentes AI por setor + decisões mais ricas.
4. Persistência/career/setup completo.
5. Build Windows + profiling + correção de warnings.
