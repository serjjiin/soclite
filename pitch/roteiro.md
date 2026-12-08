# Roteiro do pitch — SOC Lite

Duração-alvo: **cerca de 4:00**, em 7 slides. O limite da avaliação é de 3 a 5 minutos.

Como ler as marcações:

- **[clique]** = avance o slide.
- *(pausa)* = respire um segundo.
- Palavras em **negrito** = enfatize na fala.

---

## Slide 1 · Capa (0:00–0:25)

Uma clínica descobre, três semanas depois, que um funcionário criou uma conta de administrador às três da manhã. *(pausa)* Ninguém viu isso a tempo, porque não havia nenhum alerta.

Foi esse tipo de cenário que me fez construir o **SOC Lite**: um mini-SIEM próprio que dá a pequenas e médias empresas o essencial de um Centro de Operações de Segurança, sem depender de ferramentas caras nem de uma equipe dedicada.

**[clique]**

## Slide 2 · O problema (0:25–1:10)

Esse não é um caso isolado. Clínicas, escolas, escritórios, lojas: a maioria das pequenas e médias empresas produz eventos de segurança todos os dias. Falha de login, acesso negado, malware, transferência incomum de dados.

*(pausa)* O problema não é falta de dado. **É falta de alguém olhando para ele**, de forma estruturada, separando o urgente do ruído e dizendo o que fazer.

Sem isso, o incidente só aparece quando o dano já é grande: vazamento, ransomware, prejuízo financeiro e de reputação.

**[clique]**

## Slide 3 · A solução (1:10–2:05)

O SOC Lite fecha esse ciclo em quatro passos.

1. **Um:** você cadastra os ativos críticos da empresa e a criticidade de cada um.
2. **Dois:** os eventos chegam por uma API protegida por chave.
3. **Três:** um motor de sete regras avalia cada evento em tempo real, cobrindo desde força bruta até malware e uso indevido de privilégio.
4. **Quatro:** quando uma regra dispara, nasce um alerta já priorizado por severidade, sem duplicar ruído, e com um playbook de resposta anexado.

*(pausa)* O que um analista levaria horas para perceber, olhando log por log, o SOC Lite sinaliza no instante em que o evento chega.

**[clique]**

## Slide 4 · Na prática (2:05–2:20)

E isso **não é mockup**. *(aponte à esquerda)* Este é o dashboard rodando, com os alertas priorizados por severidade. *(aponte à direita)* E este é um alerta crítico de criação de usuário privilegiado, com o playbook dizendo o passo a passo da resposta.

**[clique]**

## Slide 5 · O diferencial (2:20–2:50)

E tudo isso é **implementação própria**. Não é Wazuh, não é TheHive, não é Splunk com outra cara.

Backend em ASP.NET, banco PostgreSQL, frontend em Vue e motor de regras: tudo pensado para ser simples e auditável, rodando self-hosted, para quem não tem orçamento de SIEM corporativo nem um CSIRT estruturado.

**[clique]**

## Slide 6 · Próximos passos (2:50–3:25)

O MVP **já roda de ponta a ponta**. No curto prazo vêm o ajuste de regras pela interface e o controle de acesso. Depois, relatórios exportáveis e alertas por e-mail, Telegram e Slack.

E, numa trilha mais longa, a governança de dados pessoais, porque resposta a incidente e proteção de dados deveriam andar juntas desde o início, e não só depois que o incidente acontece.

**[clique]**

## Slide 7 · Fechamento (3:25–4:00)

Lembra da clínica que só descobriu o problema três semanas depois? *(pausa)* Com o SOC Lite, esse alerta teria aparecido no dashboard na mesma madrugada, com um playbook dizendo exatamente o que fazer.

Foi isso que eu quis construir: **o essencial de um SOC, para quem não tem um.** Muito obrigado!

---

## Checklist de gravação e entrega

Se o ensaio passar de 4:30, enxugue o slide 6 primeiro. Acima de 5:00, a nota é descontada.

- [ ] Prints do slide 4 prontos e sem dados pessoais reais
- [ ] Webcam ligada e rosto visível durante toda a gravação
- [ ] Ensaiar cronometrando pelo menos duas vezes
- [ ] Gravar com a própria voz, sem voz de IA nem avatar
- [ ] Gravar um teste de 10 segundos para conferir áudio e enquadramento
- [ ] Gravar a tomada final: navegador em tela cheia (`F`) + OBS com a webcam no canto
- [ ] Subir no YouTube como **Não listado** e marcar "Não é conteúdo para crianças"
- [ ] Colar o link no campo "Coloque o link do seu pitch aqui" e enviar a avaliação
