# Prompts iniciais para agentes

## Prompt 1 — Planejamento

Leia o README.md, CLAUDE.md/AGENTS.md e todos os arquivos da pasta docs antes de propor qualquer implementação.

Quero iniciar o desenvolvimento do SOC Lite como uma ferramenta própria e funcional, não como agregador de ferramentas prontas.

Primeiro, analise o contexto do projeto e proponha um plano incremental de implementação do MVP 0.1 usando ASP.NET Core 8, PostgreSQL, Entity Framework Core, Vue 3 com TypeScript e Docker Compose.

Não implemente ainda. Entregue:
1. arquitetura proposta;
2. estrutura de pastas;
3. ordem das tarefas;
4. riscos técnicos;
5. primeiro passo recomendado.

## Prompt 2 — Primeiro passo

Aprovado. Implemente apenas o primeiro passo: criar a estrutura inicial do repositório com backend ASP.NET Core 8, frontend Vue 3 TypeScript e docker-compose com PostgreSQL. Não implemente regras ainda. Ao final, explique como rodar localmente e quais arquivos foram criados.

## Prompt 3 — CRUD de ativos

Implemente somente o CRUD de Assets no backend e uma tela simples no frontend para listar, cadastrar, editar e remover ativos. Mantenha o escopo simples. Ao final, explique como testar manualmente.

## Prompt 4 — Eventos

Implemente o endpoint POST /api/events e GET /api/events. Salve os eventos no banco. Ainda não implemente todas as regras; apenas prepare o serviço de ingestão. Ao final, inclua exemplos de payload para teste.

## Prompt 5 — Regra de múltiplas falhas

Implemente a regra de múltiplas falhas de login: mais de 5 eventos LoginFailed do mesmo username em 10 minutos devem gerar um alerta High. Não implemente outras regras ainda. Ao final, explique como simular o alerta.
