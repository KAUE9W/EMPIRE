# HANDOFF - EMPIRE

## Versão de trabalho após revisão

Comece no escritório. Ande até a mesa com WASD e pressione E. Crie o fundador e escolha setor, origem, dificuldade, localização, ano e distribuição do capital. O mínimo do setor limita o orçamento. É possível carregar o slot 1 ou o automático.

- Shift corre, Ctrl libera o cursor, E abre ou fecha o terminal, Esc pausa e Tab abre o celular.
- H escolhe cargo e senioridade. N abre o estúdio. Escolha o investimento e o orçamento. Após um investimento concluído, selecione o produto e volte com N para definir o preço e lançar.
- O investe no produto selecionado. K emite ordem de departamento. U e I alteram o preço.
- Espaço pausa o tempo. 1 a 5 ajustam pausa, 1×, 2×, 5× e 10×. Page Down avança um dia e Page Up uma semana.
- F5 salva no slot 1, F9 restaura. Há salvamento automático mensal e recuperação pelo backup.
- O celular permite aportar até R$ 50 mil por vez. Insolvência crítica persistente por dois fechamentos pode encerrar a empresa. A reserva líquida permite recomeçar. Sem o mínimo, há recomeço financiado em Jogos, salvo falência pessoal definitiva.

## Ainda fora da beta completa

Os setores compartilham o estúdio. Faltam os fluxos específicos de treino e benchmarks de IA, engenharia e testes de veículos e cadeias próprias dos demais setores. Também faltam pesquisa completa, contratos entre empresas, leilões, aquisições, holdings, executivos, IA adaptativa, crises macroeconômicas, simulação de juros e garantias pessoais, aparência, animações de interação, múltiplos slots manuais, áudio e testes de escala. A porta é decorativa. Ver [especificação](ESPECIFICACAO.md).

## Referências visuais aplicadas

A visão geral reúne indicadores e gráficos com base nos fechamentos do diário contábil. Risco estima o caixa futuro mantendo o consumo atual. A tabela de Produtos permite escolher um produto e consultar investimentos. Bolsa negocia ações fictícias com dinheiro pessoal, em lotes de 10. A cotação é determinada pela simulação. A reserva pode diminuir tanto com operações de bolsa quanto com aportes.

## Histórico anterior

## Estado atual (2027-01-01)
- Projeto Unity 6000.7.1f1 (URP 3D) em `C:\Users\kauew\Downloads\Projetos Aleatorios\Economy\EMPIRE`.
- Simulação jogável no Editor (bootstrap runtime): empresa AI demo + concorrente, produtos/investimentos, mercado, risco/falência, HR, ordens, notícias, save/load, EmpireOS e escritório 3D runtime.
- Testes EditMode: **25/25 PASS** (`EMPIRE/test-results.xml`).

## O que foi implementado neste ciclo
- **Setores (7/7 registrados):** AI, Automotive, Smartphone, GameDev, Semiconductor, Banking, Retail. Cada módulo define atributos, investimentos, cargos, riscos/oportunidades e starter company.
- **Bootstrap genérico por setor:** debug agora contrata/ordena/cria produto com base no módulo do setor atual. Tecla `M` alterna/cria empresa demo por setor (playable beta multi-setor).
- **EmpireOS v0.1:** dashboard dark (uGUI runtime), KPIs, abas Financeiro/Produtos/Investimentos/RH/Risco, feed de notícias, ações (contratar/demitir/ordem/depto/preço/tempo/save/load/novo produto).
- **3D office runtime:** `OfficeSceneBuilder` + `SimpleFirstPersonController` + `ComputerTerminal` (E para abrir OS, Tab alterna OS). `OfficeScene.unity` criada (base SampleScene).
- **Simulação:** stall de investimento/projeto sem caixa (sem progresso/custo), limpeza de IDs ativos concluídos/falhos, alertas deduplicados, `LaunchProduct` publica evento.
- **Save/load v3:** clock/career/companies/products/investments/projects/employees/news; apply atômico (build antes do clear), purge de IDs órfãos, restore de player por `Career.CompanyId`/`IsPlayerControlled`.
- **Notícias/concorrente:** `NewsFeed` + eventos (projeto/falência/lançamento/fechamento mensal) + `CompetitorAiSystem` com NovaMind AI.
- **Testes novos:** `SectorRegistryTests` valida registro dos 7 setores e criação de company/produto/investimento.

## Como validar
- Testes: `cd C:\Users\kauew\Downloads\Projetos Aleatorios\Economy\EMPIRE; & "C:\Users\kauew\AppData\Local\Unity\bin\unity.exe" test "C:\Users\kauew\Downloads\Projetos Aleatorios\Economy\EMPIRE" --mode editmode --format json`
  - PowerShell pode retornar exit code 1 por stderr do VBCSCompilerPreWarmer; confiar em `\"success\": true` e `test-results.xml`.
- Play no Editor (Unity 6000.7.1f1): abrir `EMPIRE` e dar Play. Bootstrap cria runtime automaticamente.
  - Controles: Space pausa, 1-4 velocidade, D/W avança tempo, H contrata, J demite, O ordem produto, K ordem depto, U/I preço, N novo produto, M troca setor demo, F5 salva, F9 carrega, E usa computador, Tab abre/fecha EmpireOS.

## Limitações / riscos
- Setores estão registrados e simuláveis, mas ainda sem fluxos profundos específicos por setor (ex.: linha de produção automotiva, live ops completo, crédito/inadimplência bancária real, supply chain varejo).
- EmpireOS usa ações debug (sem formulário completo de criação/seleção/contratos).
- Save não inclui decisões/carreira avançada/configurações/estado interno completo de IA.
- Sem build Windows/profile; sem áudio; sem arte 3D final.
- Warnings: `FindObjectOfType` deprecated no HUD legado; `DateTime?` warning de serialização no ProductInstance.

## Próximo corte recomendado
1. Aprofundar AI e Automotive (fluxos setoriais reais com UX no EmpireOS).
2. EmpireOS v0.2: criação/seleção de produto e ordens por contexto, gráficos mais próximos da referência.
3. Concorrentes por setor e decisões econômicas mais ricas.
4. Career/setup/save slots UI.
5. Build Windows + profiling + limpeza de warnings.
