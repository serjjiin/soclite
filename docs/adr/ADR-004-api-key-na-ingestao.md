# ADR-004 — API key na ingestão e adiamento da autenticação de usuário

- Status: Aceito
- Data: 2026-06-10
- Decisores: Conselho técnico (Engenheiro AppSec, Tech Lead, Produto)

## Contexto

O `docs/SECURITY_REQUIREMENTS.md` permite que a autenticação de usuário fique fora
do MVP inicial, desde que esteja no roadmap. Porém, uma API de ingestão de eventos
totalmente aberta é, ironicamente, uma fragilidade numa ferramenta de segurança:
qualquer um poderia injetar eventos e, com isso, forjar alertas.

Implementar autenticação completa de usuários (login, sessões, RBAC) no MVP 0.1
contraria o escopo incremental e atrasa o fluxo principal.

## Decisão

- **Ingestão (`POST /api/events`)** será protegida por uma **API key estática**
  enviada no header `X-Api-Key`, lida de variável de ambiente. Separa o canal de
  sensores/simulador da API de gestão.
- **Autenticação de usuário (login, RBAC)** fica **fora do MVP 0.1** e permanece no
  roadmap (versões futuras).
- Nenhum segredo é versionado; a chave vive em variável de ambiente, com
  `.env.example` documentando a variável sem valor real.

## Justificativa

- Fecha o buraco de segurança mais óbvio com custo de implementação mínimo.
- Demonstra postura de segurança consciente para a banca avaliadora.
- Mantém o escopo do MVP enxuto, sem construir um subsistema de identidade.

## Consequências positivas

- Ingestão protegida contra injeção trivial de eventos.
- Separação clara entre canal de coleta (API key) e API de gestão.
- Configuração por ambiente, sem segredos no repositório.

## Trade-offs

- API key estática não identifica usuários nem oferece RBAC — é um controle de
  canal, não de identidade.
- Rotação de chave é manual no MVP.
- Endpoints de gestão (assets, alertas, dashboard) ficam sem autenticação no MVP;
  aceitável apenas em ambiente local/demonstração e registrado como dívida.

## Revisão futura

Introduzir autenticação de usuário e autorização por papéis (ver roadmap) e,
possivelmente, chaves por origem/sensor com rotação.
