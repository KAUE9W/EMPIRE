# Setor: Automotivo

## Estado
- Módulo base implementado (`Sectors/Automotive/AutomotiveSectorModule.cs`)
- Catálogo inicial: 10 investimentos, 10 cargos, 15 atributos de produto.

## Mecânicas alvo (spec)
- Categorias: hatch/sedan/SUV/picape/esportivo/luxo/elétrico/híbrido/utilitário.
- Projeto com componentes (motor, bancos, suspensão, freios, aero, interior, bateria EV).
- Pipeline: conceito -> projeto -> engenharia -> protótipo -> testes -> ajustes -> prep industrial -> produção -> lançamento.
- Testes: segurança, consumo, desempenho, durabilidade, conforto, ruído, qualidade, confiabilidade.
- Trade-offs: potência x consumo; conforto x custo/peso; material barato x durabilidade.

## Próximos passos
- Criar `VehicleProductInstance` com specs completas.
- Sistema de testes simulados e relatórios.
- App EmpireOS: Vehicle Studio (projeto, BOM simplificada, testes, showroom).
