# Regras de Detecção — SOC Lite

## Regra 1 — Múltiplas falhas de login

Condição:

- eventType = LoginFailed
- mesmo username
- mais de 5 ocorrências
- janela de 10 minutos

Severidade: High

Alerta: Múltiplas falhas de login para o usuário {username}

Playbook recomendado: Multiple failed logins

## Regra 2 — Login administrativo fora do horário comercial

Condição:

- eventType = AdminLogin
- horário antes das 08:00 ou depois das 18:00

Severidade: High

Alerta: Login administrativo fora do horário comercial

## Regra 3 — Criação de usuário privilegiado

Condição:

- eventType = AdminUserCreated

Severidade: Critical

Alerta: Novo usuário privilegiado criado

## Regra 4 — Serviço crítico parado

Condição:

- eventType = ServiceStopped
- ativo com criticality = High ou Critical

Severidade: High

Alerta: Serviço crítico parado em ativo importante

## Regra 5 — Acesso negado repetido

Condição:

- eventType = AccessDenied
- mesmo username ou sourceIp
- mais de 10 ocorrências
- janela de 15 minutos

Severidade: Medium

Alerta: Acessos negados repetidos

## Regra 6 — Malware detectado

Condição:

- eventType = MalwareDetected

Severidade: Critical

Alerta: Possível malware detectado em endpoint ou servidor

## Regra 7 — Transferência incomum de dados

Condição:

- eventType = LargeDataTransfer

Severidade: High

Alerta: Transferência incomum de grande volume de dados
