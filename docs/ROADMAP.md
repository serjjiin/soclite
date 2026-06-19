# Roadmap — SOC Lite

Próximos passos do produto. O **MVP 0.1 está encerrado**; os itens abaixo são
evoluções **fora do escopo inicial** (ver a seção *Fora do escopo inicial* do
`CLAUDE.md` e [Segurança e limitações](SEGURANCA_E_LIMITACOES.md)). Podem ser
priorizados conforme a demanda. Faz parte da documentação principal — ver o
[Manual do SOC Lite](MANUAL_SOC_LITE.md).

## Versão 0.1 — Protótipo funcional ✅ (encerrado)

- Estrutura backend, frontend e banco.
- CRUD de ativos.
- Ingestão de eventos por API com `X-Api-Key`.
- Motor de regras com as 7 regras do MVP + supressão de duplicados.
- Geração de alertas com ciclo de status.
- Dashboard básico.
- Playbooks recomendados.
- Simulador de eventos e roteiro de demonstração.

Estado detalhado em [Status atual](STATUS_ATUAL.md).

## Próximas evoluções (pós-MVP)

Priorizadas para aproximar o SOC Lite de um produto operável:

- **Ingestão visual de eventos**: tela no frontend para enviar eventos (hoje só por
  API/simulador).
- **Gestão de regras pela UI**: habilitar/desabilitar e ajustar limiares/janelas das
  regras sem editar o seed/banco nem fazer deploy.
- **Autenticação de usuário**: login no frontend e nas APIs de leitura (hoje
  abertas; só a ingestão exige API key).
- **RBAC**: papéis e permissões (analista, gestor, admin) com escopos de ação.
- **Relatórios e exportação**: relatórios de incidentes, indicadores de tempo de
  resposta e exportação (CSV/PDF).
- **Integrações**: webhooks e notificações (e-mail/Telegram/Slack), abertura de
  ticket.
- **Testes E2E**: cobertura ponta a ponta do fluxo evento → alerta → resposta.
- **Deploy**: pipeline e implantação além do `docker compose` local (HTTPS, cofre de
  segredos, observabilidade — ver [Segurança e limitações](SEGURANCA_E_LIMITACOES.md)).

## Trilhas de mais longo prazo

- **Coleta real**: importação de JSON/CSV, coleta de logs do SO, filtros avançados.
- **Governança**: classificação de dados pessoais, matriz de criticidade,
  indicadores de SLA.
- **Detecção avançada**: correlação entre eventos, *threat intelligence* externa.

> Itens previstos como **fora do MVP inicial** no `CLAUDE.md`: agente Windows, coleta
> real de syslog, machine learning, SIEM/EDR externos, bloqueio automático de conta,
> multi-tenant, permissões avançadas, threat intel, relatórios PDF e integrações de
> notificação. Entram aqui como roadmap, não como compromisso do MVP.
