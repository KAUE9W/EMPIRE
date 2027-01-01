# TEST RESULTS

## Revisão de carreira e interface

- EditMode 40/40 em [Logs/EditMode.xml](../Logs/EditMode.xml). Inclui controle de preço extremo, folha, gastos por mês, sete concorrentes, desenvolvimento, insolvência, virada de ano, restauração de datas e negociação de ações.
- PlayMode 1/1 em [Logs/PlayMode.xml](../Logs/PlayMode.xml). O personagem chega à mesa, o teste chama a interação, preenche o fundador e a empresa por código, percorre as sete páginas e salva e restaura uma carreira em slot temporário. Não cobre digitação nem todos os cliques.
- Windows x64 compilado. O argumento -empireSmoke inicia uma simulação de demonstração isolada sem salvar a carreira. A execução normal abre no escritório.

## Histórico
# TEST RESULTS

## 2027-01-01 — EditMode
- Comando: `unity test "C:\Users\kauew\Downloads\Projetos Aleatorios\Economy\EMPIRE" --mode editmode --format json`
- Resultado: **PASSOU (14/14)**
- Suites:
  - `Empire.Tests.EditMode.LedgerTests` (3)
  - `Empire.Tests.EditMode.SimulationCoreTests` (7)
  - `Empire.Tests.EditMode.MarketSimulationTests` (2)
  - `Empire.Tests.EditMode.SaveLoadTests` (2)
- Evidência: `C:\Users\kauew\Documents\Projeto Padrão\test-results.xml`

### Cobertura validada
- Ledger partidas dobradas: lançamento balanceado, rejeição de desbalanceado, receita/despesa/lucro/equação contábil.
- Investimento: melhora atributo alvo sem mexer em atributo não relacionado; retornos decrescentes; conclusão/falha; evento de projeto concluído.
- Falência/risco: empresa saudável permanece ativa; empresa sem caixa e dívida alta vira risco alto/insolvente/falida.
- Simulação: custo diário de investimento debitado; OPEX mensal sem caixa gera contas a pagar e mantém ledger balanceado.
- Mercado: produto lançado gera unidades/receita e posta no ledger; produto não lançado não vende.
- Save/load: round-trip restaura empresa/produto/investimento/relógio/journal; checksum detecta adulteração.

### Observações
- Warnings de VBCSCompiler/dotnet no ambiente (não bloquearam compilação final).
- Unity CLI retornou exit code 1 por ruído de stderr no PowerShell, mas JSON/XML confirmaram sucesso.


## Verificação gráfica do executável

Materiais OfficeLit e OfficeGlow incluídos em Resources. Escritório conferido por captura da câmera em Windows com Direct3D 11 e configuração padrão. Capturas em Builds/Windows/Empire-*.png. A captura da câmera exclui o formulário IMGUI.
