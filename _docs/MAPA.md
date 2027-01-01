# EMPIRE | Mapa da revisão inicial

O jogador funda uma empresa e responde pelas consequências das decisões de contratação, investimento, lançamento e preço. O escritório dá acesso ao EmpireOS. Antes da revisão, a partida começava com a Astra Intelligence, três funcionários, um produto à venda e investimentos em curso.

## Plano original da revisão

1. Recuperar a parte ausente de EmpireOSController.cs e compilar. O compilador do Unity encontrou CS1513 na linha 276. Faltam também definições chamadas por Refresh e BuildUi. O resultado de 25 testes aprovados é anterior à edição.
2. Unificar a entrada do escritório e da interface. O projeto usa o novo Input System e os scripts consultam UnityEngine.Input. Validar que caminhar com W e D e digitar o nome da empresa não avançam o calendário.
3. Oferecer Nova carreira e Continuar. Permitir nome do fundador, empresa, cidade e setor. Mostrar capital e custos antes da confirmação. Manter a demonstração separada. QuickSave hoje grava Player e dificuldade Normal fixos.
4. Validar uma carreira de IA até o primeiro fechamento. Contratar, investir, lançar, vender, conferir despesas contra o livro contábil, salvar e reabrir. Conferir identidade, caixa, data e velocidade. Repetir em Automotivo antes de aprofundar os outros setores.

## Pontos para testes de regressão

- Comparar despesas mensais com os lançamentos de produtos, projetos e investimentos. Conferir a cobrança de 15 mil sem equipe.
- Comparar demanda com preços de 1, 10 e 100 vezes a referência. Verificar a divergência entre Semiconductor e Semiconductors no mercado.
- Recarregar a partida em 5× e 10× e nos dias 29 e 30 do fevereiro simulado. Garantir que um vínculo de carreira inválido não transfira o controle para um concorrente.

## Arquivos adicionados

- [StockMarket.cs](../Assets/Empire/Finance/StockMarket.cs)
- [Empire.PlayModeTests.asmdef](../Assets/Empire/Tests/PlayMode/Empire.PlayModeTests.asmdef)
- [FirstDayTests.cs](../Assets/Empire/Tests/PlayMode/FirstDayTests.cs)
- [ExchangeView.cs](../Assets/Empire/UI/ExchangeView.cs)
- [FinancialCharts.cs](../Assets/Empire/UI/FinancialCharts.cs)
- [OperationsView.cs](../Assets/Empire/UI/OperationsView.cs)
- [BusinessOperations.cs](../Assets/Empire/World/BusinessOperations.cs)
- [CareerSetup.cs](../Assets/Empire/World/CareerSetup.cs)
- [WindowsSmoke.cs](../Assets/Empire/World/WindowsSmoke.cs)

## Inventário

Fotografia anterior à criação deste mapa. Os scripts de jogo têm sua função indicada. Configurações, recursos do Unity e documentos estão indexados para consulta. Metadados de importação, caches, logs, preferências locais e arquivos gerados pela IDE ficam fora do índice.


### _docs

- [_docs/AGENTS.md](../_docs/AGENTS.md)
- [_docs/ARCHITECTURE.md](../_docs/ARCHITECTURE.md)
- [_docs/BUGS.md](../_docs/BUGS.md)
- [_docs/DECISIONS.md](../_docs/DECISIONS.md)
- [_docs/HANDOFF.md](../_docs/HANDOFF.md)
- [_docs/PERFORMANCE.md](../_docs/PERFORMANCE.md)
- [_docs/PROJECT_STATE.md](../_docs/PROJECT_STATE.md)
- [_docs/ROADMAP.md](../_docs/ROADMAP.md)
- [_docs/sectors/AI.md](../_docs/sectors/AI.md)
- [_docs/sectors/AUTOMOTIVE.md](../_docs/sectors/AUTOMOTIVE.md)
- [_docs/TASKS.md](../_docs/TASKS.md)
- [_docs/TEST_RESULTS.md](../_docs/TEST_RESULTS.md)

### Assets

- [Assets/Empire/AI/CompetitorAiSystem.cs](../Assets/Empire/AI/CompetitorAiSystem.cs) — Concorrente NovaMind e decisões mensais
- [Assets/Empire/Companies/BankruptcySystem.cs](../Assets/Empire/Companies/BankruptcySystem.cs) — Alertas, recuperação e falência
- [Assets/Empire/Companies/CompanyModels.cs](../Assets/Empire/Companies/CompanyModels.cs) — Estado da empresa e departamentos
- [Assets/Empire/Companies/SimulationController.cs](../Assets/Empire/Companies/SimulationController.cs) — Criação da empresa e processamento diário e mensal
- [Assets/Empire/Core/DomainEvents.cs](../Assets/Empire/Core/DomainEvents.cs) — Eventos da simulação
- [Assets/Empire/Core/Ids.cs](../Assets/Empire/Core/Ids.cs) — Identificadores de domínio
- [Assets/Empire/Core/Money.cs](../Assets/Empire/Core/Money.cs) — Valores monetários em centavos
- [Assets/Empire/Core/ServiceRegistry.cs](../Assets/Empire/Core/ServiceRegistry.cs) — Registro de serviços
- [Assets/Empire/Core/SimulationClock.cs](../Assets/Empire/Core/SimulationClock.cs) — Calendário, pausa e velocidades
- [Assets/Empire/Economy/MarketSimulator.cs](../Assets/Empire/Economy/MarketSimulator.cs) — Demanda, capacidade, preço e vendas
- [Assets/Empire/Economy/NewsFeed.cs](../Assets/Empire/Economy/NewsFeed.cs) — Histórico de notícias
- [Assets/Empire/Empire.Runtime.asmdef](../Assets/Empire/Empire.Runtime.asmdef)
- [Assets/Empire/Employees/EmployeeModels.cs](../Assets/Empire/Employees/EmployeeModels.cs) — Dados dos funcionários
- [Assets/Empire/Employees/EmployeeService.cs](../Assets/Empire/Employees/EmployeeService.cs) — Contratação, desligamento e folha
- [Assets/Empire/Finance/AccountType.cs](../Assets/Empire/Finance/AccountType.cs) — Tipos de contas contábeis
- [Assets/Empire/Finance/Ledger.cs](../Assets/Empire/Finance/Ledger.cs) — Lançamentos e saldos em partidas dobradas
- [Assets/Empire/Persistence/SaveModels.cs](../Assets/Empire/Persistence/SaveModels.cs) — Estrutura da carreira e do save
- [Assets/Empire/Persistence/SaveService.cs](../Assets/Empire/Persistence/SaveService.cs) — Gravação e restauração do mundo
- [Assets/Empire/Products/InvestmentEngine.cs](../Assets/Empire/Products/InvestmentEngine.cs) — Progresso e efeitos dos investimentos
- [Assets/Empire/Products/ProductModels.cs](../Assets/Empire/Products/ProductModels.cs) — Produtos, atributos e ordens
- [Assets/Empire/Products/ProjectSimulator.cs](../Assets/Empire/Products/ProjectSimulator.cs) — Execução dos projetos
- [Assets/Empire/Sectors/ArtificialIntelligence/AiSectorModule.cs](../Assets/Empire/Sectors/ArtificialIntelligence/AiSectorModule.cs) — Catálogo de inteligência artificial
- [Assets/Empire/Sectors/Automotive/AutomotiveSectorModule.cs](../Assets/Empire/Sectors/Automotive/AutomotiveSectorModule.cs) — Catálogo automotivo
- [Assets/Empire/Sectors/Banking/BankingSectorModule.cs](../Assets/Empire/Sectors/Banking/BankingSectorModule.cs) — Catálogo bancário
- [Assets/Empire/Sectors/GameDevelopment/GameDevSectorModule.cs](../Assets/Empire/Sectors/GameDevelopment/GameDevSectorModule.cs) — Catálogo de jogos
- [Assets/Empire/Sectors/Retail/RetailSectorModule.cs](../Assets/Empire/Sectors/Retail/RetailSectorModule.cs) — Catálogo de varejo
- [Assets/Empire/Sectors/SectorContracts.cs](../Assets/Empire/Sectors/SectorContracts.cs) — Contratos e registro de setores
- [Assets/Empire/Sectors/Semiconductor/SemiconductorSectorModule.cs](../Assets/Empire/Sectors/Semiconductor/SemiconductorSectorModule.cs) — Catálogo de semicondutores
- [Assets/Empire/Sectors/Smartphone/SmartphoneSectorModule.cs](../Assets/Empire/Sectors/Smartphone/SmartphoneSectorModule.cs) — Catálogo de smartphones
- [Assets/Empire/Tests/EditMode/Empire.EditModeTests.asmdef](../Assets/Empire/Tests/EditMode/Empire.EditModeTests.asmdef)
- [Assets/Empire/Tests/EditMode/HrAndOrdersTests.cs](../Assets/Empire/Tests/EditMode/HrAndOrdersTests.cs) — Testes de RH e ordens
- [Assets/Empire/Tests/EditMode/LedgerTests.cs](../Assets/Empire/Tests/EditMode/LedgerTests.cs) — Testes contábeis
- [Assets/Empire/Tests/EditMode/MarketSimulationTests.cs](../Assets/Empire/Tests/EditMode/MarketSimulationTests.cs) — Testes de mercado
- [Assets/Empire/Tests/EditMode/ReviewFixesTests.cs](../Assets/Empire/Tests/EditMode/ReviewFixesTests.cs) — Regressões de correções anteriores
- [Assets/Empire/Tests/EditMode/SaveLoadTests.cs](../Assets/Empire/Tests/EditMode/SaveLoadTests.cs) — Testes de persistência
- [Assets/Empire/Tests/EditMode/SectorRegistryTests.cs](../Assets/Empire/Tests/EditMode/SectorRegistryTests.cs) — Testes dos sete módulos
- [Assets/Empire/Tests/EditMode/SimulationCoreTests.cs](../Assets/Empire/Tests/EditMode/SimulationCoreTests.cs) — Testes do núcleo da simulação
- [Assets/Empire/UI/EmpireDebugHUD.cs](../Assets/Empire/UI/EmpireDebugHUD.cs) — Painel de diagnóstico legado
- [Assets/Empire/UI/EmpireOSController.cs](../Assets/Empire/UI/EmpireOSController.cs) — Interface de gestão incompleta
- [Assets/Empire/World/ComputerTerminal.cs](../Assets/Empire/World/ComputerTerminal.cs) — Interação com o computador
- [Assets/Empire/World/GameBootstrap.cs](../Assets/Empire/World/GameBootstrap.cs) — Inicialização da demo, atalhos e carreira
- [Assets/Empire/World/OfficeSceneBuilder.cs](../Assets/Empire/World/OfficeSceneBuilder.cs) — Construção do escritório em execução
- [Assets/Empire/World/SimpleFirstPersonController.cs](../Assets/Empire/World/SimpleFirstPersonController.cs) — Movimento e câmera em primeira pessoa
- [Assets/InputSystem_Actions.inputactions](../Assets/InputSystem_Actions.inputactions)
- [Assets/Readme.asset](../Assets/Readme.asset)
- [Assets/Scenes/OfficeScene.unity](../Assets/Scenes/OfficeScene.unity)
- [Assets/Scenes/SampleScene.unity](../Assets/Scenes/SampleScene.unity)
- [Assets/Settings/DefaultVolumeProfile.asset](../Assets/Settings/DefaultVolumeProfile.asset)
- [Assets/Settings/Mobile_Renderer.asset](../Assets/Settings/Mobile_Renderer.asset)
- [Assets/Settings/Mobile_RPAsset.asset](../Assets/Settings/Mobile_RPAsset.asset)
- [Assets/Settings/PC_Renderer.asset](../Assets/Settings/PC_Renderer.asset)
- [Assets/Settings/PC_RPAsset.asset](../Assets/Settings/PC_RPAsset.asset)
- [Assets/Settings/SampleSceneProfile.asset](../Assets/Settings/SampleSceneProfile.asset)
- [Assets/Settings/UniversalRenderPipelineGlobalSettings.asset](../Assets/Settings/UniversalRenderPipelineGlobalSettings.asset)
- [Assets/TutorialInfo/Editor/ReadmeEditor.cs](../Assets/TutorialInfo/Editor/ReadmeEditor.cs)
- [Assets/TutorialInfo/Icons/URP.png](../Assets/TutorialInfo/Icons/URP.png)
- [Assets/TutorialInfo/Readme.cs](../Assets/TutorialInfo/Readme.cs)
- [Assets/TutorialInfo/StyleSheets/ReadmeEditor.uss](../Assets/TutorialInfo/StyleSheets/ReadmeEditor.uss)
- [Assets/TutorialInfo/StyleSheets/ReadmeEditorDark.uss](../Assets/TutorialInfo/StyleSheets/ReadmeEditorDark.uss)
- [Assets/TutorialInfo/StyleSheets/ReadmeEditorLight.uss](../Assets/TutorialInfo/StyleSheets/ReadmeEditorLight.uss)

### Packages

- [Packages/manifest.json](../Packages/manifest.json)
- [Packages/packages-lock.json](../Packages/packages-lock.json)

### ProjectSettings

- [ProjectSettings/AudioManager.asset](../ProjectSettings/AudioManager.asset)
- [ProjectSettings/ClusterInputManager.asset](../ProjectSettings/ClusterInputManager.asset)
- [ProjectSettings/DynamicsManager.asset](../ProjectSettings/DynamicsManager.asset)
- [ProjectSettings/EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset)
- [ProjectSettings/EditorSettings.asset](../ProjectSettings/EditorSettings.asset)
- [ProjectSettings/GraphicsSettings.asset](../ProjectSettings/GraphicsSettings.asset)
- [ProjectSettings/InputManager.asset](../ProjectSettings/InputManager.asset)
- [ProjectSettings/MemorySettings.asset](../ProjectSettings/MemorySettings.asset)
- [ProjectSettings/MultiplayerManager.asset](../ProjectSettings/MultiplayerManager.asset)
- [ProjectSettings/NavMeshAreas.asset](../ProjectSettings/NavMeshAreas.asset)
- [ProjectSettings/PackageManager.policy](../ProjectSettings/PackageManager.policy)
- [ProjectSettings/PackageManagerSettings.asset](../ProjectSettings/PackageManagerSettings.asset)
- [ProjectSettings/Physics2DSettings.asset](../ProjectSettings/Physics2DSettings.asset)
- [ProjectSettings/PhysicsCoreProjectSettings2D.asset](../ProjectSettings/PhysicsCoreProjectSettings2D.asset)
- [ProjectSettings/PresetManager.asset](../ProjectSettings/PresetManager.asset)
- [ProjectSettings/ProjectAuditorSettings.asset](../ProjectSettings/ProjectAuditorSettings.asset)
- [ProjectSettings/ProjectSettings.asset](../ProjectSettings/ProjectSettings.asset)
- [ProjectSettings/ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt)
- [ProjectSettings/QualitySettings.asset](../ProjectSettings/QualitySettings.asset)
- [ProjectSettings/SceneTemplateSettings.json](../ProjectSettings/SceneTemplateSettings.json)
- [ProjectSettings/ShaderGraphSettings.asset](../ProjectSettings/ShaderGraphSettings.asset)
- [ProjectSettings/TagManager.asset](../ProjectSettings/TagManager.asset)
- [ProjectSettings/TimeManager.asset](../ProjectSettings/TimeManager.asset)
- [ProjectSettings/UnityConnectSettings.asset](../ProjectSettings/UnityConnectSettings.asset)
- [ProjectSettings/URPProjectSettings.asset](../ProjectSettings/URPProjectSettings.asset)
- [ProjectSettings/VersionControlSettings.asset](../ProjectSettings/VersionControlSettings.asset)
- [ProjectSettings/VFXManager.asset](../ProjectSettings/VFXManager.asset)
- [ProjectSettings/XRSettings.asset](../ProjectSettings/XRSettings.asset)
