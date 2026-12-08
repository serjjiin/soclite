# Prompt para o Claude Code: prints da aplicação

**Como usar:** abra o Claude Code na **raiz do repositório** (`~/dev/repo/soclite`) e cole tudo o que está dentro do bloco abaixo.

```
Tarefa: tirar 2 prints reais do SOC Lite rodando e colocá-los no slide 4 do meu pitch, em pitch/apresentacao.html.

Contexto:
- Leia pitch/README.md (seção 3) antes de começar.
- O slide 4 já está pronto e lê as imagens destes caminhos EXATOS:
    pitch/prints/01-dashboard.png
    pitch/prints/02-alerta-critico-playbook.png
  Não precisa editar o HTML, só gerar os arquivos com esses nomes.
- Esta tarefa é só de documentação do pitch. NÃO altere backend, frontend, banco, scripts nem docs do SOC Lite. NÃO faça commit.

Passos:
1. Siga docs/DEMO_ROTEIRO.md (seções 1 a 3) para subir o ambiente:
   - confira se o .env existe e tem SOCLITE_INGESTION_API_KEY (não imprima o valor da chave);
   - rode `docker compose up -d --build` e espere `curl http://localhost:8080/api/health` responder ok;
   - carregue a chave do .env sem exibi-la e rode ./scripts/simulate-demo-events.sh. O esperado é 7/7 PASS.
   Se algo falhar, pare e me explique antes de tentar consertar.
2. Use só os dados fictícios do simulador e do seed. Nada de nomes, e-mails, CPFs ou IPs reais.
3. Tire os prints com Playwright (ex: `npx playwright` com Chromium headless), viewport 1920x1080, apenas a página, sem barra do navegador:
   a) http://localhost:5173/dashboard → salve em pitch/prints/01-dashboard.png
   b) o detalhe do alerta Critical "Novo usuário privilegiado criado" (Regra 3), com o playbook visível.
      Descubra o id por GET http://localhost:8080/api/alerts e abra http://localhost:5173/alerts/<id>.
      Se o playbook ficar abaixo da dobra, role até ele ou use um print de página inteira recortado para 16:9.
      Salve em pitch/prints/02-alerta-critico-playbook.png
   Se a tela tiver muito espaço vazio, pode usar zoom de 125% para os elementos ficarem legíveis no slide.
4. Me mostre os dois prints e espere meu ok. Se eu pedir, refaça.
5. Abra pitch/apresentacao.html#4 no Playwright e tire um print do slide 4 para confirmar que as imagens apareceram (sem o quadro "Print pendente"). Me mostre.
6. Ao final, rode `docker compose down` (sem -v, para não apagar o banco) e me diga:
   - quais arquivos foram criados;
   - se algo deu errado ou ficou diferente do esperado.

Se precisar instalar o Playwright, instale fora do repositório (ex: em /tmp ou com npx) e não adicione nada ao package.json do frontend.
```
