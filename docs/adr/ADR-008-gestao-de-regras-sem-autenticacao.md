# ADR-008 — Gestão de regras pela API sem autenticação (até o login)

- Status: Aceito
- Data: 2026-12-08
- Decisores: Responsável pelo projeto, com apoio do Claude Code

## Contexto

O MVP 0.1 foi encerrado com as 7 regras de detecção configuradas só pelo seed. O
[ADR-002](ADR-002-motor-de-regras-hibrido.md) já previa que os parâmetros guardados
na `DetectionRule` (`enabled`, `severity`, `threshold`, `timeWindowMinutes`,
`recommendedPlaybookId`) seriam ajustados por uma tela de gestão. A Tarefa 12 entrega
essa tela e os endpoints `GET /api/rules`, `GET /api/rules/{id}` e
`PUT /api/rules/{id}`.

O SOC Lite ainda não tem autenticação de usuário. Hoje só a ingestão
(`POST /api/events`) exige credencial, a API key do [ADR-004](ADR-004-api-key-na-ingestao.md).
As demais rotas, inclusive as de escrita (`/api/assets` e
`PATCH /api/alerts/{id}/status`), são abertas.

O `PUT /api/rules/{id}` é mais sensível que as outras escritas: desligar uma regra ou
subir muito um limiar faz o SOC Lite **parar de detectar** uma ameaça, sem deixar
sinal no dashboard.

Opções avaliadas:

1. Deixar o endpoint aberto, como as demais rotas, e documentar o risco.
2. Proteger com a API key de ingestão. Não funciona para a tela: o navegador
   precisaria conhecer a chave, que então deixaria de ser segredo.
3. Implementar autenticação e RBAC antes da gestão de regras.
4. Entregar só a leitura agora e a edição depois do login.

## Decisão

Adotar a **opção 1**: `PUT /api/rules/{id}` fica aberto até existir autenticação de
usuário, com estas mitigações:

- Só os parâmetros do ADR-002 são editáveis. `name` e `eventType` são somente
  leitura, porque o seed casa a regra pelo nome e o `RuleEngine` casa a classe de
  avaliação pelo tipo de evento.
- Validação fechada: severidade no enum; `threshold` entre 1 e 1000;
  `timeWindowMinutes` entre 1 e 1440; limiar e janela só nas regras que os usam
  (Regras 1 e 5); playbook precisa existir.
- Rastro mínimo: a `DetectionRule` ganha `UpdatedAt`, mostrado na tela, para que uma
  alteração não passe despercebida.
- O risco fica registrado em [Segurança e limitações](../SEGURANCA_E_LIMITACOES.md).

## Justificativa

- Segue o padrão atual do MVP, em que as escritas de alertas e ativos também são
  abertas. Proteger só esta rota não fecharia a superfície exposta.
- A autenticação é o próximo item do [Roadmap](../ROADMAP.md) e vai proteger todas as
  rotas de uma vez, com papéis definidos.
- O uso previsto continua sendo laboratório, ensino e demonstração, nunca uma
  instância exposta na internet.

## Consequências positivas

- A gestão de regras sai agora, como previsto no ADR-002 e no pitch.
- As alterações valem a partir do próximo evento, sem deploy: o `RuleEngine` relê a
  configuração a cada evento ([ADR-003](ADR-003-avaliacao-sincrona-no-request.md)).

## Trade-offs

- Qualquer pessoa com acesso de rede à API pode desligar ou afrouxar uma regra.
- `UpdatedAt` diz **quando** a regra mudou, mas não **quem** mudou nem o valor
  anterior. Isso só é possível com login e um histórico de alterações.

## Revisão futura

Quando a autenticação existir:

- exigir usuário autenticado no `PUT /api/rules/{id}`, restrito a um papel de gestão;
- avaliar um histórico de alterações (quem, quando, valores antes e depois).
