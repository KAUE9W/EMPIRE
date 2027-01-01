# BUGS

## Correções após a revisão inicial

- CS1513 e métodos ausentes no EmpireOS, conflito WASD com passagem de tempo e terminal inacessível.
- Folha fictícia, despesas mensais incompletas e demanda positiva com preço extremo.
- Perda do fundador, data do fechamento, avaliação de risco, velocidades e dia simulado na recarga.
- Falência instantânea e repetição do evento após o encerramento.

## Histórico anterior

## Corrigidos
- [x] BUG-001 — `manifest.json` com BOM quebrou Package Manager (UTF-8 BOM). Correção: reescrever sem BOM.
- [x] BUG-002 — CS0246 `FinancialSnapshot` em `BankruptcySystem.cs` (faltava `using Empire.Finance;`).
- [x] BUG-003 — CS0019 em `EmployeeModels.cs` (`float * decimal`). Correção: cast explícito.
- [x] BUG-004 — API mismatch em testes (`MinDurationDays`/`CreateDefaultChart`) e enum/clock (`Fast2X`/`AdvanceOneDay`).
- [x] BUG-005 — `EmpireDebugHUD` sem `using Empire.World;`.
- [x] BUG-006 — SaveService assumiu campos inexistentes no domínio (Product/Investment). Correção: DTO alinhado ao modelo real.
- [x] BUG-007 — `RebuildFromJournal` inserido na classe errada (quebra de chave). Correção: mover para `Ledger`.
- [x] BUG-008 — `SimulationClock` gerava `DateTime` inválido (calendário 30 dias x mês real). Correção: `SyncCurrentDate()` com clamp para dia válido do mês real.

## Abertos
- [ ] BUG-009 — `GameBootstrap` usa `FindObjectOfType` (warning de API obsoleta no Unity 6+ em algum momento). Baixa prioridade.
- [ ] BUG-010 — Sem cena de gameplay/editor setup ainda; bootstrap roda por runtime hook, mas falta UI/fluxo real de jogo.
