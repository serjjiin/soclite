# Requisitos de Segurança — SOC Lite

## Princípios

- Não armazenar segredos no repositório.
- Usar variáveis de ambiente.
- Validar entrada de dados na API.
- Não implementar ações automáticas destrutivas no MVP.
- Registrar eventos importantes de operação.
- Evitar exposição desnecessária de dados sensíveis.

## MVP

- Autenticação pode ficar fora do MVP inicial, mas deve estar no roadmap.
- O ambiente local deve usar credenciais de desenvolvimento.
- Dados simulados não devem representar dados pessoais reais.
