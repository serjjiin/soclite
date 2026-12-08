# Pitch SOC Lite — Módulo 3 da pós

Esta pasta tem tudo o que é preciso para apresentar e gravar o pitch do SOC Lite.

Os materiais de gravação de uso pessoal (guia do dia, coleção de cenas do OBS, teleprompter e notas de sessão) ficam só na cópia local e não são versionados. Ver `pitch/.gitignore`.

| Arquivo | O que é |
|---|---|
| `apresentacao.html` | **Os slides.** São 7 slides em um único arquivo, que abre no navegador. |
| `roteiro.md` | A fala de cada slide, com os tempos (cerca de 4 minutos no total). |
| `PROMPT_CLAUDE_CODE.md` | Prompt para o Claude Code tirar os prints da aplicação e colocá-los no slide 4. |
| `prints/` | Pasta onde ficam os prints. O slide 4 lê as imagens daqui. |

---

## 1. Abrir e apresentar

1. Dê dois cliques em `apresentacao.html`, ou rode `xdg-open pitch/apresentacao.html`. Funciona no Chrome, no Chromium e no Firefox.
2. Use estes atalhos:

| Tecla | Ação |
|---|---|
| `→`, `Espaço`, `PageDown` ou clique | Próximo slide |
| `←`, `PageUp` | Slide anterior |
| `F` | Tela cheia (liga e desliga) |
| `N` | Mostra ou esconde as notas do apresentador (a fala do slide) |
| `H` | Esconde a dica de atalhos no canto |
| `Home` / `End` | Primeiro / último slide |

Os slides são 16:9 (1920×1080) e se ajustam ao tamanho da janela. As fontes vêm do Google Fonts, então abra com internet pelo menos uma vez.

## 2. Ordem dos slides

| # | Slide | Tempo |
|---|---|---|
| 1 | Capa: a cena da clínica | 0:00–0:25 |
| 2 | O problema | 0:25–1:10 |
| 3 | A solução: 4 passos | 1:10–2:05 |
| 4 | **Na prática: prints da aplicação** | 2:05–2:20 |
| 5 | O diferencial | 2:20–2:50 |
| 6 | Próximos passos | 2:50–3:25 |
| 7 | Fechamento | 3:25–4:00 |

O limite da avaliação é de 3 a 5 minutos.

## 3. Os prints do slide 4

O slide 4 procura **exatamente** estes arquivos:

```
pitch/prints/01-dashboard.png                (dashboard com os alertas)
pitch/prints/02-alerta-critico-playbook.png  (detalhe do alerta Critical "Novo usuário privilegiado criado", com o playbook)
```

Enquanto as imagens não existirem, o slide mostra um quadro tracejado escrito "Print pendente". Basta salvar os PNGs com esses nomes e recarregar a página (`F5`).

Há duas formas de gerar os prints:

- **Com o Claude Code (recomendado):** abra o Claude Code na raiz do repositório e cole o conteúdo de `PROMPT_CLAUDE_CODE.md`. Ele sobe a aplicação, gera os dados de demonstração, tira os prints e confere o slide.
- **Na mão:** suba o ambiente seguindo `docs/DEMO_ROTEIRO.md`, rode `scripts/simulate-demo-events.sh` e tire os prints de `http://localhost:5173/dashboard` e do alerta crítico em `http://localhost:5173/alerts`. Use a janela em 1920×1080 ou proporção 16:9.

> **Antes de usar um print:** confira se não aparece nenhum dado pessoal real (nomes, e-mails, IPs reais). Use só os dados fictícios do simulador.

## 4. Gravar o vídeo

1. Abra `apresentacao.html` e aperte `F` para tela cheia.
2. No **OBS Studio**, monte uma cena com duas fontes:
   - **Captura de janela:** a janela do navegador com os slides.
   - **Dispositivo de captura de vídeo:** a webcam, num canto da tela.
3. Grave em MKV e use Arquivo → Remuxar gravações para gerar o MP4. Confira os atalhos de gravação com o navegador em foco.
4. Leia a fala de `roteiro.md` (deixe o arquivo aberto em outra tela ou impresso).

Regras da avaliação:

- Voz própria. Voz de IA e avatar são proibidos.
- Entre 3 e 5 minutos.
- Suba no YouTube como **Não listado**, nunca como "Privado".

## 5. Exportar em PDF (opcional)

No navegador, aperte `Ctrl+P` e escolha "Salvar como PDF". Marque **"Gráficos de fundo"** e deixe as margens em "Nenhuma". Cada slide vira uma página.

## 6. Observações

- Existe também uma versão online destes slides, no artifact "Pitch SOC Lite" do Claude, com 6 slides e sem o slide de prints. **A versão desta pasta é a principal.** Se mudar algo, mude aqui.
- O conteúdo de cada slide está no próprio `apresentacao.html`, em blocos `<section>` com comentários. A fala fica no `<aside>` de cada slide.
- Esta pasta é versionada, e o repositório é público. Antes de adicionar um arquivo aqui, confira se ele não tem dados pessoais. Arquivos de uso pessoal vão no `pitch/.gitignore`.
