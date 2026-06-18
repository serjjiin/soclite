# Cenários de Demonstração — SOC Lite

Roteiro reproduzível para demonstrar o SOC Lite ao vivo (pitch e validação do MVP).
O cenário principal é o caminho feliz completo; os demais cenários exercitam as
outras regras.

> Para o **roteiro de apresentação de 5–8 minutos**, o **checklist pré-demo** e o
> **troubleshooting**, veja [`DEMO_ROTEIRO.md`](DEMO_ROTEIRO.md). Este documento
> detalha os cenários por regra.

> Pré-requisitos da demo:
> - `docker compose up` com todos os serviços saudáveis.
> - Seed carregado: ativos de exemplo, os 6 playbooks e as 7 regras de detecção.
> - API key de ingestão configurada por variável de ambiente (header `X-Api-Key`).
> - Script simulador disponível em `scripts/` (ver abaixo).

---

## Demo automatizada (script)

Todas as 7 regras já têm lógica implementada (Tarefas 7 e 10A). O caminho mais
rápido para reproduzir a demonstração é o simulador:

```bash
SOCLITE_INGESTION_API_KEY=sua-chave ./scripts/simulate-demo-events.sh
```

O script (ver `scripts/README.md`) envia os eventos de cada cenário abaixo,
imprime o `alertsCreated` esperado/obtido com **PASS/FAIL**, mostra o resumo do
dashboard e os links do frontend (`/dashboard`, `/alerts`). Cada execução usa um
identificador único, então pode ser rodado várias vezes sem falso `FAIL` por
supressão de duplicados. Os passos manuais abaixo continuam válidos para uma
demonstração guiada/explicativa.

---

## Cenário Principal — Múltiplas falhas de login

Demonstra o fluxo end-to-end: ativo → evento → regra → alerta → supressão →
dashboard → análise → playbook → encerramento.

### Passo a passo

1. **Ativo crítico cadastrado**
   Garantir (via seed ou tela de Assets) um ativo com `criticality = High` ou
   `Critical`, por exemplo:
   ```json
   {
     "name": "SRV-APP-01",
     "type": "Server",
     "ipAddress": "192.168.0.10",
     "hostname": "srv-app-01",
     "criticality": "High",
     "owner": "Equipe de TI"
   }
   ```

2. **Script simulando 6 falhas de login**
   O simulador envia 6 eventos `LoginFailed` para o mesmo `username` dentro de
   10 minutos, todos com `X-Api-Key`:
   ```json
   {
     "assetId": "<uuid-do-ativo>",
     "eventType": "LoginFailed",
     "username": "admin",
     "sourceIp": "192.168.0.55",
     "message": "Falha de login para usuário admin",
     "rawData": { "origin": "simulator", "attempt": 1 },
     "occurredAt": "2026-06-10T12:00:00Z"
   }
   ```
   (As 6 requisições variam apenas `attempt` e `occurredAt`.)

3. **Regra de múltiplas falhas acionada**
   Ao processar o **6º** evento (mais de 5 na janela de 10 minutos), o motor de
   regras dispara a Regra 1. A resposta da ingestão indica `alertsCreated: 1`.

4. **Alerta High criado**
   É criado um alerta:
   - `title`: "Múltiplas falhas de login para o usuário admin"
   - `severity`: `High`
   - `status`: `Open`
   - `recommendedPlaybookId`: playbook **Multiple failed logins**
   - `dedupKey`: derivada de `ruleId + username` (e/ou `sourceIp`)

5. **Supressão de duplicados funcionando**
   Enviar um **7º** e **8º** `LoginFailed` para o mesmo `username` dentro da janela.
   A resposta retorna `alertsCreated: 0`: como já existe alerta ativo
   (`Open`/`InAnalysis`) com a mesma `dedupKey`, **nenhum novo alerta é criado**.
   O dashboard continua mostrando **um** alerta para a condição.

6. **Alerta aparecendo no dashboard**
   O dashboard reflete o disparo: contadores de "alertas abertos" e "alertas High"
   incrementados; o alerta aparece em "últimos alertas".

7. **Usuário abre o alerta**
   Na lista de alertas, o analista abre o detalhe: vê ativo afetado, `username`,
   `sourceIp`, severidade e a regra que disparou.

8. **Playbook recomendado**
   O detalhe exibe o playbook **Multiple failed logins**, com os passos de
   investigação (verificar usuário, IP de origem, login bem-sucedido posterior,
   validar com o usuário, etc.).

9. **Alteração de status até Resolved**
   O analista percorre o ciclo de resposta atualizando o status:
   `Open → InAnalysis → Contained → Resolved`
   (ou `FalsePositive`, se for o caso). O dashboard atualiza os contadores.

### Resultado esperado da demo

Um único alerta `High`, sem duplicatas, com playbook recomendado e ciclo de status
completo — demonstrando detecção, deduplicação e resposta orientada.

---

## Cenários das demais regras (2–7)

Cenários adicionais para enriquecer a demonstração — **todos já implementados** e
cobertos pelo simulador. A Regra 2 (login fora de horário) exige `occurredAt` fora
do expediente: o script usa o último sábado às 12:00 UTC (fim de semana dispara em
qualquer fuso e respeita a validação de "não no futuro").

### A. Login administrativo fora de horário (Regra 2)

- **Evento**: `AdminLogin` com `occurredAt` fora da janela comercial (antes de
  08:00 ou após 18:00), considerando o **timezone de negócio** configurado
  (ver ADR-006).
- **Esperado**: alerta `High` "Login administrativo fora do horário comercial".
- **Demonstra**: regra stateless sensível a horário e conversão de fuso.

### B. Malware detectado (Regra 6)

- **Evento**: `MalwareDetected` em um ativo.
- **Esperado**: alerta `Critical` "Possível malware detectado em endpoint ou
  servidor", com playbook **Malware detected**.
- **Demonstra**: regra de evento único com severidade máxima e playbook de contenção.

### C. Transferência incomum de dados (Regra 7)

- **Evento**: `LargeDataTransfer`.
- **Esperado**: alerta `High` "Transferência incomum de grande volume de dados",
  com playbook **Large data transfer** (que prevê avaliar impacto em dados pessoais
  e acionar o responsável por proteção de dados — gancho LGPD).
- **Demonstra**: vínculo com proteção de dados/LGPD.

### D. Criação de usuário privilegiado (Regra 3)

- **Evento**: `AdminUserCreated`.
- **Esperado**: alerta `Critical` "Novo usuário privilegiado criado", com playbook
  **Privileged user created**.
- **Demonstra**: detecção de abuso/erro em gestão de identidades privilegiadas.

> Outras regras previstas (não obrigatórias na demo principal): **Serviço crítico
> parado** (Regra 4, `ServiceStopped` em ativo de alta criticidade) e **Acesso
> negado repetido** (Regra 5, `AccessDenied` repetido por `username`/`sourceIp`).
