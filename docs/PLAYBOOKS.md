# Playbooks — SOC Lite

## Multiple failed logins

Objetivo: investigar possível tentativa de força bruta ou uso indevido de credenciais.

Passos:

1. Verificar usuário afetado.
2. Verificar IP de origem.
3. Confirmar se houve login bem-sucedido após as falhas.
4. Validar com o usuário se as tentativas foram legítimas.
5. Bloquear temporariamente a conta, se necessário.
6. Solicitar troca de senha.
7. Verificar outros eventos do mesmo IP.
8. Registrar evidências.
9. Encerrar como resolvido ou falso positivo.

## Admin login after hours

Objetivo: investigar uso administrativo fora do padrão.

Passos:

1. Identificar conta administrativa utilizada.
2. Verificar horário e origem do acesso.
3. Confirmar com o responsável se o acesso era esperado.
4. Revisar ações realizadas após o login.
5. Trocar senha ou revogar sessão, se necessário.
6. Registrar evidências.
7. Encerrar ou escalar o incidente.

## Privileged user created

Objetivo: investigar criação de usuário privilegiado.

Passos:

1. Identificar quem criou a conta.
2. Verificar justificativa da criação.
3. Conferir permissões atribuídas.
4. Remover ou desabilitar a conta se não for autorizada.
5. Revisar outros eventos próximos.
6. Registrar evidências.
7. Escalar para gestão se necessário.

## Malware detected

Objetivo: conter possível infecção por malware.

Passos:

1. Identificar ativo afetado.
2. Isolar o equipamento da rede, se necessário.
3. Verificar eventos recentes.
4. Preservar evidências.
5. Executar verificação de segurança.
6. Confirmar status de backups.
7. Remover ameaça.
8. Monitorar recorrência.

## Large data transfer

Objetivo: investigar possível exfiltração de dados.

Passos:

1. Identificar origem e destino da transferência.
2. Verificar usuário ou processo associado.
3. Confirmar se a transferência era autorizada.
4. Identificar tipo de dado envolvido.
5. Avaliar impacto em dados pessoais ou sensíveis.
6. Preservar logs.
7. Acionar responsável por proteção de dados, se necessário.
8. Registrar conclusão.

## Critical service stopped

Objetivo: investigar a parada de um serviço crítico em ativo importante e
restabelecer a operação com segurança.

Passos:

1. Identificar o serviço e o ativo afetado.
2. Verificar se a parada foi planejada (manutenção ou janela de mudança).
3. Conferir eventos recentes no mesmo ativo.
4. Confirmar com o responsável pelo ativo.
5. Restabelecer o serviço conforme procedimento, se aplicável.
6. Registrar evidências.
7. Encerrar ou escalar o incidente.
