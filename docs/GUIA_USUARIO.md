# Guia do Usuário — SOC Lite

Como usar as telas do SOC Lite (frontend Vue 3 + TypeScript). Pressupõe o ambiente
no ar (ver [Instalação e execução](INSTALACAO.md)). Para o significado operacional
de alertas, status e severidades, ver o [Guia operacional de SOC](GUIA_OPERACAO_SOC.md).

Acesse o frontend em <http://localhost:5173>. A barra superior dá acesso a
**Dashboard**, **Alertas**, **Ativos** e **Regras**; o logotipo volta para a Home.
Em telas estreitas (celular), a barra de links rola na horizontal.

## 1. Home

Endereço: <http://localhost:5173>

- **Centro de Operações de Segurança**: tela de entrada com cartões de atalho para
  **Dashboard**, **Alertas**, **Ativos** e **Regras**.
- **Indicador de saúde da API** (badge no topo): mostra **API online** / **offline**.
- **Status da plataforma**: serviço, hora (UTC), timezone de negócio, se o banco e a
  API key de ingestão estão configurados. Botão **Atualizar** refaz a checagem.

## 2. Ativos

Endereço: <http://localhost:5173/assets>

Inventário dos ativos monitorados — é o contexto que dá significado aos alertas.

- **Listar**: exibe os ativos (nome, tipo, IP, hostname, criticidade, responsável e
  data de criação). Com o seed, há **5 ativos** de exemplo.
- **Criar**: preencha o formulário — `name`, `type` e `criticality` são obrigatórios;
  `ipAddress`, `hostname` e `owner` são opcionais. Ao salvar, surge mensagem de
  sucesso e a lista recarrega.
- **Editar**: o botão *Editar* preenche o formulário com os dados do ativo; salve
  para atualizar.
- **Remover**: há **confirmação** antes de excluir.

Validações refletidas na tela:

- **Nome duplicado** → mensagem de conflito (HTTP 409).
- **IP inválido** (ex.: `999.1.1.1`) → bloqueado no cliente; se passar, a API
  responde 400 e a mensagem é exibida.

## 3. Dashboard

Endereço: <http://localhost:5173/dashboard>

Visão operacional de eventos e alertas (consome `GET /api/dashboard/summary`).

- **Cartões de contadores**: total de eventos, total de alertas, alertas abertos,
  críticos, altos e eventos/alertas nas últimas 24h.
- **Distribuição por severidade** (Low, Medium, High, Critical) e **por status**
  (Open, InAnalysis, Contained, Resolved, FalsePositive).
- **Últimos alertas**: os mais recentes, com atalho para o detalhe.
- Botão **Atualizar** recarrega os indicadores.

## 4. Alertas

Endereço: <http://localhost:5173/alerts>

Lista de triagem dos alertas gerados pelo motor de regras.

- **Colunas**: título, severidade, status, ativo, usuário, IP e data.
- **Filtros**: por **status** e por **severity**; botões **Limpar filtros** e
  **Atualizar**.
- **Cores**: severidade e status são codificados por cor (apoio visual à priorização).
- **Detalhe →**: abre o detalhe do alerta.

## 5. Detalhe do alerta

Endereço: <http://localhost:5173/alerts/&lt;id&gt;> (via botão *Detalhe →*)

- **Dados completos**: título, descrição, severidade, status, ativo afetado,
  usuário, IP de origem, regra que disparou, `dedupKey`, data de criação e, quando
  encerrado, a **data de encerramento** (`closedAt`).
- **Playbook recomendado** (ver seção 6).
- **Troca de status** (ver seção 7).

## 6. Playbook recomendado

No detalhe do alerta, quando a regra que disparou tem um playbook associado, a tela
exibe o **playbook recomendado** com seus passos de resposta (ex.: para malware —
isolar o ativo, preservar evidências, verificar backups).

> Nem toda regra tem playbook dedicado. A **Regra 5 (Acesso negado repetido)** não
> tem playbook no seed; nesse caso o detalhe não exibe passos recomendados. Ver
> [Regras de detecção](DETECTION_RULES.md) e [Playbooks](PLAYBOOKS.md).

## 7. Troca de status

No detalhe do alerta, use o seletor de status para percorrer o ciclo de resposta:

```
Open → InAnalysis → Contained → Resolved
                              └→ FalsePositive
```

- Ao mudar para **Resolved** ou **FalsePositive**, a **data de encerramento**
  (`closedAt`) é preenchida.
- Ao voltar para **Open** / **InAnalysis** / **Contained**, a data de encerramento
  é limpa.
- O dashboard reflete a mudança nos contadores por status.

O significado de cada status e as boas práticas de triagem estão no
[Guia operacional de SOC](GUIA_OPERACAO_SOC.md).

## 8. Regras de detecção

Endereço: <http://localhost:5173/rules>

Lista as 7 regras do motor com: nome e `eventType`, **severidade**, **parâmetros**
(ex.: *mais de 5 em 10 min* — só nas regras de contagem), **playbook**
recomendado, **estado** (*Ativa* / *Desligada*) e **Alterada em** (data da última
alteração; vazio se nunca foi alterada). Regras desligadas aparecem esmaecidas.

Para ajustar, clique em **Editar** na linha da regra. O painel permite mudar:

- **Severidade** dos próximos alertas da regra.
- **Playbook recomendado** (ou *Nenhum*).
- **Regra ativa** — ao desmarcar, o SOC Lite pede confirmação: a regra deixa de
  gerar alertas até ser religada.
- **Limiar** (1–1000) e **janela em minutos** (1–1440) — só nas regras de contagem
  (*Múltiplas falhas de login* e *Acesso negado repetido*). A regra dispara quando
  há **mais de** *limiar* eventos na janela.
- **Descrição** (obrigatória, até 500 caracteres).

Clique em **Salvar**. A mudança vale **a partir do próximo evento** — alertas já
criados não mudam. Nome e `eventType` não podem ser alterados.

Exemplo: baixe o limiar de *Múltiplas falhas de login* para 3 e envie 4 falhas de
login do mesmo usuário (pela API ou pelo simulador) — o alerta surge na 4ª.

> Não há login no MVP: qualquer pessoa que acesse a tela pode alterar as regras
> (ver [Segurança e limitações](SEGURANCA_E_LIMITACOES.md), ADR-008).

## Observação

O envio de eventos **não** é feito por uma tela: eventos chegam pela API
(`POST /api/events`) ou pelo **simulador de demonstração**. Ver
[Guia de API](API_SPEC.md) e [`scripts/README.md`](../scripts/README.md). A ingestão
visual está prevista no [Roadmap](ROADMAP.md).
