# EMPIRE — Decisões

## Regras provisórias para balanceamento

O jogador precisa concluir um investimento antes de lançar. O orçamento mínimo vem do módulo de setor. Os multiplicadores de dificuldade e origem e os limites do recomeço são escolhas de design para testar. A bolsa trabalha com a reserva pessoal, taxa de 0,5% por transação e limite de 5.000 ações por rival. O projeto usa Both no Active Input Handling para compatibilizar WASD e uGUI com o Input System instalado.

## Histórico anterior

## 2026-03-17
- **D001 — Engine/stack**: Unity 6000.7.1f1, URP 3D, C#, Input System. Motivo: spec do usuário + editor já instalado.
- **D002 — Offline/no-cloud**: criação do projeto com `--no-cloud`. Motivo: spec exige offline; evita dependência.
- **D003 — Arquitetura modular**: domínios separados + `ISectorModule` por setor. Motivo: 7 setores com mecânicas distintas e expansão futura.
- **D004 — Simulação data-driven**: POCOs para estado, ScriptableObjects para definições. Motivo: save/migração/testes e desacoplamento de cenas.
- **D005 — Economia desacoplada de 3D**: sem GameObject por empresa/consumidor. Motivo: meta de escala (até 10k empresas) e performance.
- **D006 — Primeiros setores de validação**: IA + Automotivo. Motivo: cobrem dois paradigmas bem diferentes (produto digital/infra vs produto físico/industrial).
- **D007 — UI da beta**: uGUI + TextMeshPro para velocidade; manter camada de view desacoplada para eventual migração/iteração.
- **D008 — Referências visuais**: dashboards escuros com acento verde/vermelho, cards de KPI, gráficos de linha/área, tabelas de operações e painel de risco. Fonte: screenshots fornecidas pelo usuário.
- **D009 — Falência/recuperação**: sistema de risco progressivo (alerta -> restrição -> insolvência -> recuperação/falência) integrado ao ledger e IA.
