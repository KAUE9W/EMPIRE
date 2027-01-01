# Setor: Inteligência Artificial

## Estado
- Módulo base implementado (`Sectors/ArtificialIntelligence/AiSectorModule.cs`)
- Catálogo inicial: 11 investimentos, 8 cargos, 15 atributos de produto.

## Mecânicas alvo (spec)
- Produtos: LLM, assistente, coding, raciocínio, multimodal, visão, imagem, voz, leve, especializado.
- Pipeline: definição -> pesquisa -> dados -> treino simulado -> pós-treino -> avaliação -> otimização -> beta -> lançamento -> updates.
- Benchmarks fictícios derivados de atributos (math/coding/reasoning/knowledge/vision/speed/cost/efficiency).
- Monetização: free/basic/plus/pro/enterprise/API/licença/contratos/open-source.
- Infra: servidores/GPU/data center/eficiência energética.

## Próximos passos
- Criar `AIProductInstance` com parâmetros (tamanho, contexto, modalidade, custo inferência).
- Simulador de treino (progresso, custo, risco, delay).
- Avaliador de benchmark e ranking.
- App EmpireOS: AI Lab (treino, benchmarks, planos, custos).
