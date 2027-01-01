# EMPIRE — Coordenação de Agentes

## Papel do agente principal (orquestrador)
- Dono da arquitetura, integração e decisões finais.
- Não modifica arquivos ao mesmo tempo que subagentes no mesmo módulo.
- Mantém `PROJECT_STATE.md`, `TASKS.md`, `DECISIONS.md` atualizados.

## Mapa de subagentes (conforme spec)
### Equipe A — Pesquisa/Criação
- **A1 Economia/Negócios**: fórmulas de demanda, pricing, contabilidade, benchmarks setoriais.
- **A2 Gameplay/IA**: mecânicas por setor, loops, Utility AI, ordens/departamentos.
- **A3 Unity/Arquitetura**: URP, cenas, UI Toolkit/uGUI, assets, performance.

### Equipe B — Debate
- **B4 Engenharia crítica**: viabilidade, riscos, simplificações seguras.
- **B5 Qualidade/Desempenho**: diversão, clareza, custo de runtime/memória.

### Equipe C — Implementação
- **C6 Motor econômico/financeiro**: `Economy/`, `Finance/`, mercado, tempo.
- **C7 Sistemas empresariais/produtos**: `Companies/`, `Products/`, `Research/`, `Sectors/`.
- **C8 IA**: `AI/`, concorrentes, executivos, memória.
- **C9 Unity 3D/UI**: `World/`, `UI/`, cenas, input.
- **C10 Integração/persistência/otimização**: `Persistence/`, bootstrap, profiling.

### Equipe D — Auditoria
- **D11 Código**: arquitetura, bugs, padrões.
- **D12 Economia/Desempenho**: balanceamento, consistência contábil, profiling.
- **D13 Visual/Jogabilidade**: playtest, screenshots, UX.

## Protocolo
- Ciclo: Pesquisa -> Proposta -> Debate -> Aprovação -> Implementação -> Revisão -> Correção -> Teste -> Integração.
- Relato de bug: arquivo, descrição, gravidade, reprodução, esperado, correção sugerida, teste de validação.
- Sem edições concorrentes no mesmo arquivo/cena/prefab.
- Commits pequenos por fatia vertical.

## Estado atual de execução
- Orquestrador ativo: criando fundação (docs + core C#).
- Subagentes ainda não despachados (primeiro corte precisa compilar).

## PROTOCOLO OBRIGATÓRIO DE EXECUÇÃO CONTÍNUA

A partir de agora, trabalhar continuamente em todas as fases do projeto sem solicitar autorização para prosseguir entre etapas já aprovadas.

É expressamente proibido encerrar uma tarefa intermediária com perguntas como:
- Posso prosseguir?
- Deseja que eu continue?
- Posso iniciar a próxima fase?
- Quer que eu implemente o restante?
- Devo continuar com a implementação?

Todas as fases do roadmap já estão autorizadas, respeitando as permissões do ambiente.

Ao concluir uma fase:
1. Execute os testes necessários.
2. Corrija os erros encontrados.
3. Solicite revisão aos subagentes responsáveis (quando aplicável).
4. Registre resumidamente o que foi implementado.
5. Atualize TASKS.md e PROJECT_STATE.md.
6. Identifique a próxima tarefa pendente.
7. Inicie imediatamente sua implementação utilizando as ferramentas disponíveis.

Relatórios intermediários não representam o encerramento da execução.
Não finalizar resposta apenas para apresentar relatório de progresso; apresentar progresso durante a execução e continuar trabalhando.

Se uma tarefa estiver bloqueada, tentar soluções alternativas. Se persistir, registrar no BUGS/HANDOFF e prosseguir para outra tarefa independente.

Não aguardar autorização para decisões técnicas pequenas, reversíveis ou previamente aprovadas.
Utilizar os 13 subagentes para resolver dúvidas, debater soluções, implementar funcionalidades e revisar resultados (quando despachados).

Interromper execução somente quando:
- Todas as tarefas aprovadas estiverem concluídas e validadas.
- Existir bloqueio que impeça qualquer progresso adicional.
- Forem necessárias credenciais, pagamentos ou autorizações especiais.
- Uma operação destrutiva ou irreversível exigir confirmação.
- Um limite técnico da plataforma impedir a continuidade.

Antes de atingir o limite de contexto, atualizar HANDOFF.md com estado atual, tarefas pendentes e próximos passos.