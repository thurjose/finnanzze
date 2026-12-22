# Decisões do Finnanzze

Registro das decisões de produto, arquitetura e forma de trabalho. As menções ao `CLAUDE.md` se referem às instruções locais do projeto, que não são versionadas (D-081).

## Índice

**Produto e escopo**
- [D-001: Decisões anteriores à entrevista](#d-001-decisões-anteriores-à-entrevista)
- [D-002: Local do CLAUDE.md](#d-002-local-do-claudemd)
- [D-003: Modelo de uso: self-hosted](#d-003-modelo-de-uso-self-hosted)
- [D-004: Escopo em fases (MVP enxuto)](#d-004-escopo-em-fases-mvp-enxuto)
- [D-005: Moeda por conta, sem conversão](#d-005-moeda-por-conta-sem-conversão)
- [D-006: Uma pessoa por instância, com UserId](#d-006-uma-pessoa-por-instância-com-userid)
- [D-007: Categorização: regras primeiro, IA como apoio (v3)](#d-007-categorização-regras-primeiro-ia-como-apoio-v3)
- [D-008: Pagamento de fatura é transferência](#d-008-pagamento-de-fatura-é-transferência)
- [D-009: Compra parcelada com parcelas vinculadas](#d-009-compra-parcelada-com-parcelas-vinculadas)
- [D-010: Estornos e reembolsos](#d-010-estornos-e-reembolsos)
- [D-011: Transferências entre contas próprias](#d-011-transferências-entre-contas-próprias)
- [D-012: Provedor de IA: Gemini pago, com os créditos do AI Pro (v3)](#d-012-provedor-de-ia-gemini-pago-com-os-créditos-do-ai-pro-v3)

**Plataforma e front-end**
- [D-013: Plataforma: web responsiva + PWA](#d-013-plataforma-web-responsiva--pwa)
- [D-014: Layout para celular e desktop por igual](#d-014-layout-para-celular-e-desktop-por-igual)
- [D-015: Front-end em React + TypeScript, com Vite (SPA)](#d-015-front-end-em-react--typescript-com-vite-spa)
- [D-016: Monorepo, com a API servindo o front](#d-016-monorepo-com-a-api-servindo-o-front)
- [D-017: Dados no front com TanStack Query](#d-017-dados-no-front-com-tanstack-query)

**Aparência e UX**
- [D-018: Estilo visual e layouts da tela inicial](#d-018-estilo-visual-e-layouts-da-tela-inicial)
- [D-019: Tema claro/escuro automático, com troca manual](#d-019-tema-claroescuro-automático-com-troca-manual)
- [D-020: Cor da marca configurável, Índigo por padrão](#d-020-cor-da-marca-configurável-índigo-por-padrão)
- [D-021: Conteúdo da tela inicial](#d-021-conteúdo-da-tela-inicial)
- [D-022: Tela de Aparência: escopo por fase e onde salvar](#d-022-tela-de-aparência-escopo-por-fase-e-onde-salvar)
- [D-023: Estilos padrão de parcelas e categorias](#d-023-estilos-padrão-de-parcelas-e-categorias)
- [D-024: Bibliotecas de interface](#d-024-bibliotecas-de-interface)
- [D-025: Tipografia](#d-025-tipografia)
- [D-026: Navegação](#d-026-navegação)
- [D-027: Idiomas pt-BR e inglês, com formatos sempre brasileiros](#d-027-idiomas-pt-br-e-inglês-com-formatos-sempre-brasileiros)
- [D-028: Lançamento manual: painel rápido e texto rápido](#d-028-lançamento-manual-painel-rápido-e-texto-rápido)
- [D-029: Carregamento, animações e acessibilidade](#d-029-carregamento-animações-e-acessibilidade)

**Back-end**
- [D-030: .NET 10 LTS](#d-030-net-10-lts)
- [D-031: Controllers](#d-031-controllers)
- [D-032: Domínio separado + API organizada por funcionalidade](#d-032-domínio-separado--api-organizada-por-funcionalidade)
- [D-033: Código em inglês](#d-033-código-em-inglês)
- [D-034: Tratamento de erros: Result + ProblemDetails](#d-034-tratamento-de-erros-result--problemdetails)
- [D-035: Validação com FluentValidation](#d-035-validação-com-fluentvalidation)
- [D-036: Mapeamento manual](#d-036-mapeamento-manual)
- [D-037: OpenAPI nativo + Scalar](#d-037-openapi-nativo--scalar)
- [D-038: Tarefas em segundo plano com BackgroundService](#d-038-tarefas-em-segundo-plano-com-backgroundservice)
- [D-039: Tipos do front gerados com openapi-typescript + openapi-fetch](#d-039-tipos-do-front-gerados-com-openapi-typescript--openapi-fetch)
- [D-040: Acesso a dados com o DbContext direto](#d-040-acesso-a-dados-com-o-dbcontext-direto)

**Banco de dados**
- [D-041: PostgreSQL](#d-041-postgresql)
- [D-042: Nomes no banco em PascalCase (padrão do EF)](#d-042-nomes-no-banco-em-pascalcase-padrão-do-ef)
- [D-043: Dinheiro em decimal / numeric(18,2)](#d-043-dinheiro-em-decimal--numeric182)
- [D-044: Datas: DateOnly para competência, timestamptz em UTC para instantes](#d-044-datas-dateonly-para-competência-timestamptz-em-utc-para-instantes)
- [D-045: Chaves primárias Guid v7](#d-045-chaves-primárias-guid-v7)
- [D-046: Soft delete](#d-046-soft-delete)
- [D-047: Auditoria com CreatedAt/UpdatedAt automáticos](#d-047-auditoria-com-createdatupdatedat-automáticos)
- [D-048: Categorias padrão copiadas para cada usuário](#d-048-categorias-padrão-copiadas-para-cada-usuário)
- [D-049: Backup em produção](#d-049-backup-em-produção)

**Autenticação e segurança**
- [D-050: Login com ASP.NET Core Identity e sessão por cookie](#d-050-login-com-aspnet-core-identity-e-sessão-por-cookie)
- [D-051: 2FA por app autenticador no MVP; passkeys na v2](#d-051-2fa-por-app-autenticador-no-mvp-passkeys-na-v2)
- [D-052: Conta criada na configuração inicial, protegida por código](#d-052-conta-criada-na-configuração-inicial-protegida-por-código)
- [D-053: Token pessoal para o atalho do iPhone](#d-053-token-pessoal-para-o-atalho-do-iphone)
- [D-054: Segredos de integração em variáveis de ambiente](#d-054-segredos-de-integração-em-variáveis-de-ambiente)
- [D-055: Recuperação de acesso](#d-055-recuperação-de-acesso)
- [D-056: Proteções HTTP básicas no MVP](#d-056-proteções-http-básicas-no-mvp)
- [D-057: LGPD e dados enviados a terceiros](#d-057-lgpd-e-dados-enviados-a-terceiros)
- [D-058: Duração da sessão com "Manter conectado"](#d-058-duração-da-sessão-com-manter-conectado)
- [D-059: Lembrar o 2FA por 30 dias no dispositivo](#d-059-lembrar-o-2fa-por-30-dias-no-dispositivo)

**Integração com a Pluggy**
- [D-060: Sincronização agendada a cada 6h + webhook opcional](#d-060-sincronização-agendada-a-cada-6h--webhook-opcional)
- [D-061: Cliente HTTP tipado próprio para a Pluggy](#d-061-cliente-http-tipado-próprio-para-a-pluggy)
- [D-062: Aviso de expiração da autorização do Meu Pluggy](#d-062-aviso-de-expiração-da-autorização-do-meu-pluggy)
- [D-063: Histórico da primeira importação escolhido na configuração](#d-063-histórico-da-primeira-importação-escolhido-na-configuração)
- [D-064: Mapeamento das categorias da Pluggy](#d-064-mapeamento-das-categorias-da-pluggy)
- [D-065: Regras de categorização criadas a partir das correções](#d-065-regras-de-categorização-criadas-a-partir-das-correções)
- [D-066: Janela de detecção de transferências: até 3 dias](#d-066-janela-de-detecção-de-transferências-até-3-dias)
- [D-067: Atalho do iPhone fora do roadmap](#d-067-atalho-do-iphone-fora-do-roadmap)
- [D-068: Lançamentos manuais em qualquer conta, com junção automática](#d-068-lançamentos-manuais-em-qualquer-conta-com-junção-automática)
- [D-069: Simulador de compras e de orçamento na v2](#d-069-simulador-de-compras-e-de-orçamento-na-v2)

**Notificações**
- [D-070: Canais de notificação: avisos no app, push do PWA e e-mail](#d-070-canais-de-notificação-avisos-no-app-push-do-pwa-e-e-mail)
- [D-071: Catálogo de avisos e fases](#d-071-catálogo-de-avisos-e-fases)
- [D-072: Preferências de notificação por aviso e por canal, no MVP](#d-072-preferências-de-notificação-por-aviso-e-por-canal-no-mvp)

**Qualidade e testes**
- [D-073: Testes do back-end com xUnit v3 e AwesomeAssertions](#d-073-testes-do-back-end-com-xunit-v3-e-awesomeassertions)
- [D-074: Testes de integração com Testcontainers e PostgreSQL real](#d-074-testes-de-integração-com-testcontainers-e-postgresql-real)
- [D-075: TDD no Domain, sem meta de cobertura](#d-075-tdd-no-domain-sem-meta-de-cobertura)
- [D-076: Qualidade de código rigorosa no back-end](#d-076-qualidade-de-código-rigorosa-no-back-end)
- [D-077: Integrações externas testadas com HttpMessageHandler falso](#d-077-integrações-externas-testadas-com-httpmessagehandler-falso)
- [D-078: Testes e verificação do front](#d-078-testes-e-verificação-do-front)
- [D-079: Testes E2E com Playwright na v2](#d-079-testes-e2e-com-playwright-na-v2)

**Ambiente de desenvolvimento**
- [D-080: Ambiente de desenvolvimento](#d-080-ambiente-de-desenvolvimento)

**Git, CI/CD e deploy**
- [D-081: Repositório público, sem a pasta .claude/](#d-081-repositório-público-sem-a-pasta-claude)
- [D-082: Fluxo Git com branch e PR por etapa, CI no GitHub Actions](#d-082-fluxo-git-com-branch-e-pr-por-etapa-ci-no-github-actions)
- [D-083: Entrega por imagem Docker no GHCR, atualização por comando](#d-083-entrega-por-imagem-docker-no-ghcr-atualização-por-comando)
- [D-084: Hospedagem: Oracle Cloud (OCI) Always Free](#d-084-hospedagem-oracle-cloud-oci-always-free)
- [D-085: HTTPS com Caddy, se o acesso for público](#d-085-https-com-caddy-se-o-acesso-for-público)
- [D-086: Domínio](#d-086-domínio)

**Observabilidade**
- [D-087: Logs estruturados com Serilog](#d-087-logs-estruturados-com-serilog)
- [D-088: Erros investigados por histórico no app e logs](#d-088-erros-investigados-por-histórico-no-app-e-logs)
- [D-089: Health checks e Healthchecks.io](#d-089-health-checks-e-healthchecksio)
- [D-090: Nenhum dado sensível nos logs, verificado por teste](#d-090-nenhum-dado-sensível-nos-logs-verificado-por-teste)

**Documentação e portfólio**
- [D-091: README em inglês, com versão em português](#d-091-readme-em-inglês-com-versão-em-português)
- [D-092: Licença MIT](#d-092-licença-mit)
- [D-093: Transparência sobre o uso de IA](#d-093-transparência-sobre-o-uso-de-ia)
- [D-094: Registro de decisões em arquivo único, com resumo no README](#d-094-registro-de-decisões-em-arquivo-único-com-resumo-no-readme)
- [D-095: Modo demo com dados fictícios desde cedo](#d-095-modo-demo-com-dados-fictícios-desde-cedo)

**Forma de trabalho e repositório**
- [D-096: Autoria do código](#d-096-autoria-do-código)
- [D-097: Ritmo e nível das explicações](#d-097-ritmo-e-nível-das-explicações)
- [D-098: Sem exercícios nem perguntas ao fim das etapas](#d-098-sem-exercícios-nem-perguntas-ao-fim-das-etapas)
- [D-099: Identidade dos commits e arquivos versionados](#d-099-identidade-dos-commits-e-arquivos-versionados)
- [D-100: Estrutura da solution e versões](#d-100-estrutura-da-solution-e-versões)
- [D-101: Execução contínua, com paradas só no que importa](#d-101-execução-contínua-com-paradas-só-no-que-importa)
- [D-102: Escolhas técnicas da etapa 1](#d-102-escolhas-técnicas-da-etapa-1)
- [D-103: Modelo de lançamentos e transferências](#d-103-modelo-de-lançamentos-e-transferências)
- [D-104: Comportamento da API](#d-104-comportamento-da-api)
- [D-105: Detalhes da autenticação](#d-105-detalhes-da-autenticação)
- [D-106: Bibliotecas e padrões do front](#d-106-bibliotecas-e-padrões-do-front)
- [D-107: Cartões, faturas e parcelas](#d-107-cartões-faturas-e-parcelas)
- [D-108: Tela inicial e resumo do mês](#d-108-tela-inicial-e-resumo-do-mês)
- [D-109: Notificações, e-mail e recuperação de senha](#d-109-notificações-e-mail-e-recuperação-de-senha)
- [D-110: Imagem Docker, migrations e backup](#d-110-imagem-docker-migrations-e-backup)
- [D-111: Resultado da prova da Pluggy](#d-111-resultado-da-prova-da-pluggy)
- [D-112: Compras no cartão: lançamento manual e importação da fatura](#d-112-compras-no-cartão-lançamento-manual-e-importação-da-fatura)
- [D-113: Sincronização com a Pluggy](#d-113-sincronização-com-a-pluggy)
- [D-114: Revisão, regras e histórico da sincronização](#d-114-revisão-regras-e-histórico-da-sincronização)
- [D-115: Detalhes da revisão, do webhook e dos avisos da sincronização](#d-115-detalhes-da-revisão-do-webhook-e-dos-avisos-da-sincronização)
- [D-116: Importação da fatura do cartão em PDF](#d-116-importação-da-fatura-do-cartão-em-pdf)

---

### D-001: Decisões anteriores à entrevista
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** nome **Finnanzze** (repositório `finnanzze`); linguagem C#/.NET (versão a definir no bloco D); registro automático via Meu Pluggy em vez de lançamento manual; desenvolvimento com Claude Code.
- **Alternativas consideradas:** usar um app pronto (Despezzas) ou planilha.
- **Motivo:** parar de lançar gastos à mão, ter uma solução própria e gratuita e usar o projeto no portfólio.
- **Consequências:** a integração com o Meu Pluggy é central e limita quem pode usar a sincronização (ver D-003).

### D-002: Local do CLAUDE.md
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** o arquivo fica em `.claude/CLAUDE.md`, dentro do projeto.
- **Alternativas consideradas:** raiz do projeto (recomendada: mais visível); manter fora do projeto (não carrega sozinho).
- **Motivo:** carrega automaticamente em toda sessão e deixa a raiz mais limpa.
- **Consequências:** quem abrir o repositório pode não perceber o arquivo. Se o repositório for público, revisar o conteúdo no bloco L.

### D-003: Modelo de uso: self-hosted
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** cada pessoa roda a própria instância do Finnanzze com as próprias credenciais da Pluggy e do Meu Pluggy, como no Actual Budget.
- **Alternativas consideradas:** só eu (recomendada: mais simples); multiusuário com sync só para o autor; produto comercial com a API paga da Pluggy.
- **Motivo:** respeita os termos do Meu Pluggy (cada instância só lê os dados do próprio titular) e, ainda assim, permite que outras pessoas usem o app.
- **Consequências:**
  - Toda configuração (credenciais da Pluggy, banco, chaves de IA) vem de variáveis de ambiente ou arquivo de configuração, nunca do código.
  - A instalação precisa ser simples e documentada (provavelmente `docker-compose`) e entra no escopo do README.
  - Cada instância atende uma pessoa (ver D-006).

### D-004: Escopo em fases (MVP enxuto)
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:**
  - **MVP:** contas, transferências entre contas próprias, lançamentos, categorias com regras de categorização, cartões de crédito e faturas (com parcelas), sincronização pelo Meu Pluggy e dashboard do mês.
  - **v2:** orçamento mensal, contas recorrentes e a pagar, metas e relatórios.
  - **v3:** categorização com IA (ver D-007), investimentos e importação/exportação (CSV/OFX).
- **Alternativas consideradas:** colocar tudo no MVP (pedido inicial do autor); MVP enxuto com IA já no MVP.
- **Motivo:** ter algo funcionando cedo e reduzir o risco de o projeto ser abandonado no meio. Um núcleo bem feito vale mais no portfólio que muitas funcionalidades pela metade.
- **Consequências:**
  - O roadmap da seção 7 vai ser ajustado no fim da Fase 0.
  - Verificado em 2026-12-01: a tabela de cobertura da Pluggy marca o conector MeuPluggy com suporte a Investments e Investment Transactions (e também Accounts, Credit Cards e Transactions). Ainda falta confirmar com dados reais se os bancos do autor entregam investimentos por ele. Fonte: https://docs.pluggy.ai/docs/connectors-coverage

### D-005: Moeda por conta, sem conversão
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** cada conta guarda o código da sua moeda (ISO 4217: BRL, USD...). Os lançamentos herdam a moeda da conta. Os relatórios separam os valores por moeda e não fazem conversão. Fuso horário: America/Sao_Paulo.
- **Alternativas consideradas:** só BRL (recomendação inicial); multi-moeda completa com cotação histórica e consolidação em BRL.
- **Motivo:** cobre uma eventual conta em outra moeda sem trazer API de câmbio, arredondamento e IOF.
- **Consequências:** não existe saldo total consolidado entre moedas diferentes. Compras internacionais no cartão continuam em BRL, como aparecem na fatura.

### D-006: Uma pessoa por instância, com UserId
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** cada instância atende uma pessoa, mas todas as entidades do usuário têm `UserId` desde o início.
- **Alternativas consideradas:** uma pessoa sem `UserId`; várias pessoas por instância (família).
- **Motivo:** o custo agora é baixo (uma coluna e um filtro), e virar multiusuário depois sairia caro.
- **Consequências:** as consultas sempre filtram por usuário. O login continua necessário (bloco F).

### D-007: Categorização: regras primeiro, IA como apoio (v3)
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** a categoria de uma transação é definida nesta ordem:
  1. regras do usuário;
  2. categoria devolvida pela Pluggy, mapeada para as categorias do app;
  3. IA, só para o que sobrar, com a chave configurável por instância; o que a IA decide vai para a fila de revisão.
- **Alternativas consideradas:** IA categorizando tudo; IA local (Ollama); nenhuma IA.
- **Motivo:** manda o mínimo de dados para fora e o app funciona sem IA. Lembrar que o nível gratuito da Gemini API pode usar os dados enviados para melhorar os produtos da Google.
- **Consequências:**
  - Verificado em 2026-12-01: o Google AI Pro **não inclui uma chave de API**. Ele dá **US$ 10/mês em créditos da Gemini API** (cada concessão vale 12 meses), que funcionam também em apps externos. Para usar:
    1. criar uma conta de faturamento Cloud pré-paga, com depósito mínimo de US$ 5;
    2. resgatar os créditos no AI Studio com a conta principal da assinatura;
    3. gerar uma chave de API paga.
  - A cota diária do plano vale só na interface do AI Studio. Fonte: https://aistudio.google.com/docs/google-ai-plans
  - Pelos termos da API, com uma conta de faturamento Cloud ativa, todo o uso conta como "Paid Service": os dados não são usados para melhorar os produtos da Google. Fonte: https://ai.google.dev/gemini-api/terms-archive/terms_09_25_25 (arquivo de 09/2025; reconfirmar os termos vigentes na v3).
  - Nunca usar uma chave do nível gratuito com dados reais.
  - O provedor de IA fica atrás de uma interface, para permitir trocar de provedor.

### D-008: Pagamento de fatura é transferência
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** o gasto no cartão conta na data de cada compra (competência). O pagamento da fatura pela conta corrente é registrado como transferência conta → cartão e não conta como gasto.
- **Alternativas consideradas:** contar o gasto só no pagamento da fatura (regime de caixa).
- **Motivo:** mostra em que o dinheiro foi gasto e quando, sem contar o mesmo valor duas vezes.
- **Consequências:**
  - O cartão é modelado como uma conta com saldo devedor.
  - O pagamento da fatura que chega pela Pluggy precisa ser reconhecido como transferência (ver D-011).
  - O mês da compra pode ser diferente do mês em que o dinheiro sai da conta.

### D-009: Compra parcelada com parcelas vinculadas
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** uma compra parcelada gera um registro da compra, ligado a N parcelas. Cada parcela cai na sua fatura e no seu mês. A interface mostra o resumo da compra, por exemplo "12x de R$ 100,00 (total R$ 1.200,00)", e quantas parcelas faltam ("faltam 7"), com um visual de progresso.
- **Alternativas consideradas:** um lançamento único com o valor total; parcelas soltas, sem vínculo.
- **Motivo:** faturas e orçamento ficam corretos mês a mês, e dá para ver o total comprometido e quanto falta pagar.
- **Consequências:**
  - O modelo de dados fica mais complexo (compra → parcelas).
  - O visual do progresso de parcelas vai ser prototipado no bloco C.
  - Verificado em 2026-12-01 (fonte: https://v2.docs.pluggy.ai/en/docs/products/credit-card-installments):
    - No Open Finance, cada transação de cartão traz `creditCardMetadata.installmentNumber` e `totalInstallments`, mas **não traz `totalAmount`** (valor total da compra), que só existe em conectores diretos.
    - **Não há um id que agrupe as parcelas.** A Pluggy recomenda agrupar por `installmentNumber` + `totalInstallments`, data da primeira parcela e nome do estabelecimento (heurística).
    - **Parcelas futuras dependem do banco:** alguns bancos mandam todas de uma vez, outros só a parcela de cada fatura.
  - Por isso:
    - o app precisa **projetar as parcelas futuras** sozinho e conciliá-las quando as reais chegarem;
    - o total da compra é **calculado** (soma das parcelas), não lido da API, já que a primeira parcela pode ter centavos de diferença.
  - Em aberto: o conector MeuPluggy aparece na tabela de conectores diretos, mas os bancos por trás dele são conectados via Open Finance. Confirmar com dados reais quais campos chegam. Isso só dá para testar com a conta real, porque o Sandbox não é o MeuPluggy.

### D-010: Estornos e reembolsos
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** um estorno no cartão abate a compra original e a categoria dela. Um Pix recebido entra como receita por padrão, e o usuário pode marcá-lo como reembolso de um gasto específico, que então é abatido.
- **Alternativas consideradas:** tudo abate o gasto (o app não consegue adivinhar qual gasto um Pix reembolsa); tudo é receita (distorce os gráficos por categoria).
- **Motivo:** é automático onde dá para detectar e manual onde não dá.
- **Consequências:** é preciso um vínculo opcional entre um lançamento de entrada e o gasto que ele reembolsa.

### D-011: Transferências entre contas próprias
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** o app detecta pares de saída e entrada (mesmo valor, datas próximas, contas do mesmo usuário) e sugere a transferência para o usuário confirmar. Transferências não contam como gasto nem como receita.
- **Alternativas consideradas:** detectar e aplicar sozinho (risco de casar errado em silêncio); marcar à mão.
- **Motivo:** fica automático sem erro silencioso.
- **Consequências:** é preciso uma fila de sugestões ou de revisão (pode ser a mesma fila de revisão da categorização, ver D-007). A janela de datas ("próximas" = ± N dias) vai ser definida no bloco G.

### D-012: Provedor de IA: Gemini pago, com os créditos do AI Pro (v3)
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** a etapa de IA da D-007 usa a Gemini API com uma chave **paga**, coberta pelos créditos mensais de um plano Google AI Pro (US$ 10/mês). O modelo é da linha Flash-Lite (ou equivalente barato), com raciocínio desligado.
- **Alternativas consideradas:**
  - ML.NET com Gemini opcional (recomendada: menos dados saem do servidor e ensina ML em .NET);
  - só ML.NET;
  - só Ollama local;
  - Gemini no nível gratuito (descartado: os dados podem ser usados para treino).
- **Motivo:**
  - melhor qualidade desde o primeiro dia, inclusive para estabelecimentos novos;
  - a implementação é mais simples;
  - o custo estimado fica abaixo de US$ 0,10/mês para ~300 transações/mês, mesmo com preços pessimistas (US$ 1,50/M de entrada, US$ 10/M de saída).
- **Consequências:**
  - Setup: uma conta de faturamento Cloud pré-paga, com depósito de US$ 5 que deve ficar como saldo (conferir no console a ordem de consumo entre créditos e saldo).
  - Os dados das transações que chegam à IA vão para a Google, sob os termos pagos.
  - Depende de manter a assinatura. Em outras instâncias self-hosted, cada pessoa configura a própria chave.
  - **Proteções obrigatórias:**
    1. limite de chamadas por dia no app;
    2. nunca reenviar uma transação que já foi categorizada;
    3. lotes de transações por chamada;
    4. alerta de orçamento no Google Cloud;
    5. nunca usar chave do nível gratuito.
  - O provedor continua atrás de uma interface (D-007), para permitir trocar depois.
  - Reconfirmar preços, modelos e termos na v3: a tabela de preços consultada em 2026-12-01 estava inconsistente.

### D-013: Plataforma: web responsiva + PWA
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** o Finnanzze é uma aplicação web responsiva, instalável como PWA (manifest e service worker).
- **Alternativas consideradas:** app nativo com .NET MAUI; web sem PWA.
- **Motivo:** um código só para celular e desktop, sem App Store e sem conta Apple Developer (US$ 99/ano). Funciona bem no modelo self-hosted.
- **Consequências:** no iOS 16.4+, o PWA instalado na tela inicial recebe Web Push (relevante para o bloco I). A integração com o iPhone é mais limitada que a de um app nativo. O atalho do iPhone, que capturaria as compras na hora, saiu do roadmap (D-067).

### D-014: Layout para celular e desktop por igual
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** o layout é pensado com o mesmo cuidado para celular e desktop.
- **Alternativas consideradas:** mobile-first (recomendada); desktop-first.
- **Motivo:** o autor quer uma boa experiência nos dois.
- **Consequências:** mais trabalho de layout e de testes, porque cada tela é revisada nos dois tamanhos. Para reduzir o custo: componentes compartilhados, e só a navegação muda (barra inferior no celular, menu lateral no desktop; confirmar no bloco C).

### D-015: Front-end em React + TypeScript, com Vite (SPA)
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** React com TypeScript, criado e empacotado com Vite como SPA. Gerenciador de pacotes: npm.
- **Alternativas consideradas:** Blazor WebAssembly; Angular; Vue; Next.js (precisa de servidor Node); React Router em modo framework; pnpm.
- **Motivo:**
  - o objetivo de carreira é full-stack .NET + React;
  - o autor já usou React, Angular e Blazor;
  - o Vite gera arquivos estáticos, que encaixam na D-016;
  - o npm já vem com o Node e não precisa de configuração.
- **Consequências:** duas linguagens no projeto. Os tipos do front devem ser gerados a partir do OpenAPI da API, para não duplicá-los à mão (decidir a ferramenta no bloco D). As bibliotecas JS também passam pela regra de conferir a licença.

### D-016: Monorepo, com a API servindo o front
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** um único repositório. O build do front (arquivos estáticos do Vite) é servido pela própria API ASP.NET Core, na mesma origem.
- **Alternativas consideradas:** mesmo repositório com deploys separados; repositórios separados.
- **Motivo:**
  - um container só para quem instalar (self-hosted, D-003);
  - sem CORS;
  - autenticação por cookie mais simples.
- **Consequências:** front e API sempre publicam juntos. Em desenvolvimento, o Vite usa um proxy para a API. O Dockerfile precisa de um estágio Node para o build do front.

### D-017: Dados no front com TanStack Query
- **Data:** 2026-12-01
- **Status:** decidida
- **Decisão:** o TanStack Query (licença MIT) cuida da busca, do cache e da revalidação dos dados da API.
- **Alternativas consideradas:** `fetch` + `useEffect` na mão; Redux Toolkit + RTK Query.
- **Motivo:** resolve carregando, erro, cache e invalidação depois de salvar, e é padrão de mercado.
- **Consequências:** conceitos novos para estudar (query keys, invalidação, mutations). O estado global fora dos dados do servidor deve ser mínimo.

### D-018: Estilo visual e layouts da tela inicial
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o estilo mistura minimalismo (cor só onde informa) com cara de app de banco. Existem três layouts, que o usuário escolhe na tela de Aparência:
  - **Limpo:** fundo neutro, sem bloco de cor;
  - **Destaque:** corpo neutro e o resumo do mês num cartão na cor da marca. É o **padrão**;
  - **Faixa:** uma faixa na cor da marca no topo, com os painéis por cima.
- **Alternativas consideradas:** um layout fixo; os nomes Minimalista/Híbrido/Banco ou Suave/Equilibrado/Intenso.
- **Motivo:**
  - o autor quer poder escolher o layout;
  - os nomes descrevem o que muda na tela, e não um gosto;
  - referência de estilo: apps de controle financeiro como Despezzas e Organizze (só como inspiração, sem copiar o visual).
- **Consequências:**
  - Para conter o custo, **o layout só muda o topo e o resumo do mês**. O resto da página é igual nos três.
  - Saídas aparecem na cor do texto nas listas. O vermelho fica para resumos e alertas.
  - Protótipo: `prototipos/tela-inicial/` (A = Limpo, B = Faixa, C = Destaque).

### D-019: Tema claro/escuro automático, com troca manual
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o tema segue a preferência do sistema (`prefers-color-scheme`), e o usuário pode fixar claro ou escuro. A escolha fica **só em Configurações > Aparência**, num **seletor com as três opções visíveis lado a lado (Automático, Claro, Escuro)**: o usuário clica na opção que quer, e a escolhida fica marcada. Não há botão que alterna a cada clique, nem botão de tema no topo das telas (ajustes de 2026-12-02).
- **Alternativas consideradas:** só claro; só escuro; botão de troca rápida no topo de cada tela (usado nos primeiros protótipos).
- **Motivo:** respeita a configuração do iPhone e do Mac. Trocar de tema é raro, então o botão não precisa ocupar espaço no topo.
- **Consequências:** toda cor é definida como variável CSS com versão clara e escura, e cada tela é revisada nos dois temas.

### D-020: Cor da marca configurável, Índigo por padrão
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a cor da marca é escolhida na tela de Aparência, entre 7 opções. O padrão é **Índigo**. Cada opção tem uma versão para o tema claro e outra para o escuro:

  | Cor | Tema claro | Tema escuro |
  |---|---|---|
  | Índigo (padrão) | #3F3CBB | #9896F5 |
  | Azul | #1F5FD6 | #7FA8F5 |
  | Petróleo | #0F6E7A | #5CC3CF |
  | Ardósia | #3B5B86 | #93B1DA |
  | Violeta | #6D3FD1 | #B497F7 |
  | Ameixa | #8B3A7E | #E08BD0 |
  | Grafite | #1F2430 | #D9DDE5 |

- **Alternativas consideradas:** uma cor fixa; incluir verde, vermelho ou âmbar.
- **Motivo:** o autor quer escolher a cor. Verde, vermelho e âmbar ficaram fora porque são as cores de entrada, saída e aviso.
- **Consequências:** cores semânticas fixas:
  - entrada: #12805C (claro) / #3CCB8F (escuro);
  - saída: #C93636 (claro) / #FF7A7A (escuro);
  - aviso: #A8670A (claro) / #F2B451 (escuro).

  Revisar o contraste (WCAG AA) de cada cor de marca com o texto por cima.

### D-021: Conteúdo da tela inicial
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a tela inicial mostra quatro blocos:
  - **resumo do mês:** saldo, entradas e saídas, a **régua do mês** (quanto das entradas já saiu x quanto do mês já passou) e a comparação com o mês anterior;
  - **gastos por categoria;**
  - **cartões e faturas:** fatura aberta, limite usado, projeção das próximas faturas com as parcelas e as parcelas em andamento;
  - **últimas transações:** com o aviso de lançamentos para revisar.
- **Alternativas consideradas:** incluir orçamento (é da v2).
- **Motivo:** responde "como estou este mês?" e "o que vou pagar?" numa tela só.
- **Consequências:** a projeção de faturas depende da projeção de parcelas (D-009). No desktop, o layout é em duas colunas, com menu lateral; no celular, uma coluna com barra inferior (detalhes na rodada C4).

### D-022: Tela de Aparência: escopo por fase e onde salvar
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **MVP:** a tela de Aparência permite trocar a cor da marca e o tema.
  - **v2:** layouts (Limpo/Destaque/Faixa), estilo de parcelas (segmentos, anel ou barra) e estilo de categorias (ícone e barra, rosca ou barras simples).
  - As preferências ficam salvas **no banco, por usuário**, com **cache local** (localStorage), para a página abrir já com a aparência certa, sem piscar.
- **Alternativas consideradas:** tudo no MVP; tudo na v2; salvar só no banco; salvar só no dispositivo.
- **Motivo:** cor e tema são baratos (variáveis CSS). As outras opções multiplicam as combinações a testar (3 × 7 × 3 × 3 × 2 = 378) e só entram com o app estável. Salvando no banco, a escolha feita no Mac aparece no iPhone.
- **Consequências:** é preciso uma entidade de preferências do usuário e um endpoint para ler e salvar. Os estilos alternativos precisam ser componentes isolados e trocáveis.

### D-023: Estilos padrão de parcelas e categorias
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** por padrão, parcelas aparecem em **segmentos** (um bloco por parcela, virando barra contínua acima de 24 parcelas), e categorias com **ícone e barra**.
- **Alternativas consideradas:** anel com o número no centro; barra fina; rosca; barras simples.
- **Motivo:** são as opções mais fáceis de ler e comparar.
- **Consequências:** esses são os únicos estilos no MVP. Os outros chegam na v2 (D-022).

### D-024: Bibliotecas de interface
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **Tailwind CSS + shadcn/ui** (componentes copiados para o repositório, com Radix por baixo);
  - **Lucide** para os ícones da interface e das categorias;
  - **Recharts** para os gráficos.
- **Alternativas consideradas:** Mantine; MUI (cara de Material, e o MUI X Pro é pago); CSS Modules puro; Phosphor; emoji nas categorias; Chart.js; Apache ECharts; SVG à mão.
- **Motivo:**
  - o código dos componentes fica no projeto, e a identidade visual é própria;
  - o tema por variáveis CSS encaixa nas D-019 e D-020;
  - os gráficos do shadcn/ui são feitos em cima do Recharts;
  - é uma stack muito pedida em vagas de React.
- **Consequências:**
  - Licenças conhecidas: Tailwind MIT, shadcn/ui MIT, Radix MIT, Lucide ISC, Recharts MIT. **Reconfirmar na instalação** (regra 10).
  - Curva de aprendizado de Tailwind.
  - Cada categoria guarda o nome de um ícone do Lucide.

### D-025: Tipografia
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** **Bricolage Grotesque** para títulos e valores de destaque, e **IBM Plex Sans** para o texto e os números em listas (com números tabulares). Os arquivos de fonte são servidos pelo próprio app, sem Google Fonts.
- **Alternativas consideradas:** só Inter; fontes do sistema.
- **Motivo:** dá identidade própria. Servir as fontes localmente evita requisições externas (privacidade), e as duas fontes usam a licença OFL.
- **Consequências:** uns 100 a 200 KB de fontes. Os protótipos usam Google Fonts só por conveniência.

### D-026: Navegação
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **Celular:** barra inferior com Início, Lançamentos, botão "+" central, Cartões e Mais.
  - **Desktop:** menu lateral fixo com Início, Lançamentos, Contas, Cartões, Categorias e Revisão (com contador de pendências).
- **Alternativas consideradas:** menu hambúrguer; barra inferior também no desktop.
- **Motivo:** é o padrão de apps de banco, o polegar alcança tudo no celular, e o desktop aproveita a largura.
- **Consequências:** são duas navegações para manter, com os mesmos destinos.

### D-027: Idiomas pt-BR e inglês, com formatos sempre brasileiros
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - A interface existe em **pt-BR e inglês**.
  - O idioma inicial vem do **idioma do dispositivo**, e o usuário pode trocar na tela de configurações.
  - Valores e datas ficam **sempre no formato brasileiro** (R$ 1.234,56, dd/MM/yyyy), qualquer que seja o idioma.
  - A tradução é feita com **react-i18next** (licença MIT, a reconfirmar na instalação).
- **Alternativas consideradas:**
  - só pt-BR (recomendada: menos manutenção);
  - só inglês;
  - formato acompanhando o idioma (recomendado: é o padrão da API Intl);
  - idioma e região configuráveis separadamente;
  - FormatJS (react-intl); Lingui.
- **Motivo:** permite mostrar o app a recrutadores de fora e ensina i18n. Os dados continuam iguais aos dos bancos brasileiros.
- **Consequências:**
  - Todo texto novo nasce nos dois idiomas, com as chaves de tradução tipadas no TypeScript.
  - A formatação de moeda e data usa sempre `pt-BR`, de propósito.
  - A API devolve códigos de erro, e o front traduz (detalhes no bloco D).
  - O idioma escolhido fica com as outras preferências (D-022).

### D-028: Lançamento manual: painel rápido e texto rápido
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - O "+" abre um **painel rápido**: valor primeiro (teclado numérico), depois categoria (as mais usadas no topo), depois salvar. Conta e data vêm preenchidas (última conta usada e hoje).
  - Um botão **"Mais campos"** abre os campos avançados: parcelas, conta, data, observação.
  - Outro botão abre o **texto rápido** ("ifood 48,90"):
    - **MVP:** separa o valor da descrição, aplica as regras de categorização (D-007), e o que não casar vai para a revisão;
    - **v3:** a IA (D-012) interpreta frases livres.
- **Alternativas consideradas:** formulário completo; texto rápido só na v2; texto rápido só na v3, com IA.
- **Motivo:** é rápido no celular, e o texto rápido simples sai barato porque reaproveita as regras.
- **Consequências:**
  - O parser precisa entender valores no formato brasileiro ("48,90", "1.234,56", "48").
  - Custo estimado da IA na v3: cerca de US$ 0,20/mês com 5 lançamentos por texto por dia, bem dentro dos créditos do AI Pro.

### D-029: Carregamento, animações e acessibilidade
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **skeletons** durante o carregamento;
  - transições curtas (150 a 200 ms), só em painéis e gráficos;
  - respeita o "reduzir movimento" do sistema (`prefers-reduced-motion`);
  - contraste **WCAG AA** como mínimo, foco visível no teclado, e cor nunca como única forma de informação (sinais + e − nos valores).
- **Alternativas consideradas:** só spinner, sem animação; animações ricas.
- **Motivo:** a interface parece rápida e é acessível sem cansar no uso diário.
- **Consequências:** cada tela precisa do seu skeleton. Estados vazios e de erro seguem a mesma linha: dizer o que aconteceu e qual é a próxima ação.

### D-030: .NET 10 LTS
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o back-end usa **.NET 10 (LTS)**.
- **Alternativas consideradas:** .NET 11 (STS), lançado em 10/11/2026.
- **Motivo:** o .NET 10 e o .NET 11 têm suporte até a mesma data, **14/11/2028**. O .NET 10 tem bibliotecas mais estáveis (Npgsql, EF Core, Testcontainers), mais material e é o que as empresas estão adotando. Verificado em 2026-12-02: https://dotnet.microsoft.com/platform/support/policy/dotnet-core
- **Consequências:** planejar a migração para o .NET 12 LTS (previsto para nov/2027) antes de nov/2028.

### D-031: Controllers
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os endpoints são escritos com **Controllers** (`[ApiController]`), organizados por funcionalidade (D-032).
- **Alternativas consideradas:** Minimal APIs (recomendada: padrão atual da Microsoft para projetos novos).
- **Motivo:** é um estilo muito comum em sistemas existentes no mercado.
- **Consequências:** o `[ApiController]` já devolve ProblemDetails em erros de model binding. Controllers devem ficar finos: recebem a requisição, chamam um service e convertem o Result em resposta HTTP.

### D-032: Domínio separado + API organizada por funcionalidade
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** dois projetos de produção, mais os de teste:
  - **Finnanzze.Domain:** entidades e regras puras (parcelas, faturas, detecção de transferências, deduplicação, parser do texto rápido), sem EF Core, HTTP ou integrações;
  - **Finnanzze.Api:** controllers, services, DTOs, validadores, EF Core e integrações (Pluggy, Gemini), com uma pasta por funcionalidade (ex.: `Features/Transactions/`).
- **Alternativas consideradas:** projeto único por funcionalidade; Clean Architecture completa (Domain/Application/Infrastructure/Api: overengineering para o tamanho do projeto); vertical slices com MediatR (licença comercial).
- **Motivo:** as regras difíceis ficam isoladas e testáveis sem a burocracia de quatro camadas.
- **Consequências:**
  - O Domain não referencia nenhum pacote de infraestrutura.
  - O mapeamento do EF fica no projeto Api (configurações com `IEntityTypeConfiguration`), não em atributos nas entidades.
  - Nomes exatos de projetos e pastas: definir na etapa 1.

### D-033: Código em inglês
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** classes, métodos, variáveis, tabelas e colunas são escritos em **inglês** (Transaction, CreditCard, Bill, Installment). Termos brasileiros sem tradução boa ficam como estão (Pix).
- **Alternativas consideradas:** português.
- **Motivo:** combina com o framework e as bibliotecas, é legível para recrutadores de fora e é o padrão de mercado.
- **Consequências:** a conversa e os documentos continuam em pt-BR. O idioma dos commits é decidido no bloco L.

### D-034: Tratamento de erros: Result + ProblemDetails
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - Erros **esperados** (validação, regra de negócio, não encontrado, conflito) voltam como um tipo **Result próprio**, escrito no projeto, sem biblioteca.
  - Erros **inesperados** são exceptions tratadas por um handler global (`IExceptionHandler`).
  - As duas respostas saem como **ProblemDetails** (RFC 9457), com um **código de erro estável** (ex.: `transaction.not_found`) que o front traduz (D-027).
- **Alternativas consideradas:** só exceptions com handler global; Result com biblioteca (ErrorOr, FluentResults).
- **Motivo:** o erro possível aparece na assinatura do método, e exceptions não viram controle de fluxo.
- **Consequências:** os services retornam `Result<T>`, e um helper converte Result em `IActionResult` com o status HTTP certo. Detalhes internos e dados financeiros nunca aparecem na resposta de erro.

### D-035: Validação com FluentValidation
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os dados de entrada são validados com **FluentValidation**, com um validador por DTO de entrada, chamado explicitamente (ou por um filtro), sem a validação automática, que não é mais recomendada. As regras de negócio (invariantes) ficam no Domain.
- **Alternativas consideradas:** DataAnnotations.
- **Motivo:** regras complexas ficam legíveis, os validadores são fáceis de testar e a biblioteca é muito usada no mercado .NET.
- **Consequências:** licença Apache-2.0 até onde se sabe; **reconfirmar na instalação** (não confundir com FluentAssertions, que virou comercial na v8). As falhas de validação viram ProblemDetails com os erros por campo.

### D-036: Mapeamento manual
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a conversão entre entidades e DTOs é feita à mão, com métodos de extensão (ex.: `ToResponse()`).
- **Alternativas consideradas:** Mapperly; AutoMapper (licença comercial).
- **Motivo:** zero mágica e fácil de depurar e explicar.
- **Consequências:** um pouco de código repetitivo, coberto pelos testes de API.

### D-037: OpenAPI nativo + Scalar
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o documento OpenAPI é gerado pelo `Microsoft.AspNetCore.OpenApi` (nativo do .NET) e exibido pelo **Scalar**, só em desenvolvimento.
- **Alternativas consideradas:** Swagger UI; Swashbuckle.
- **Motivo:** é o caminho atual da Microsoft, e o mesmo documento gera os tipos do front (D-039).
- **Consequências:** licença do Scalar (MIT, até onde se sabe): reconfirmar na instalação. Decidir na etapa de deploy se a documentação fica exposta em produção (provavelmente não).

### D-038: Tarefas em segundo plano com BackgroundService
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a sincronização com a Pluggy e as outras rotinas rodam em `BackgroundService` com `PeriodicTimer`. A data e hora da última execução bem-sucedida ficam guardadas no banco.
- **Alternativas consideradas:** Hangfire (LGPL-3.0, com painel); Quartz.NET.
- **Motivo:** zero dependências, e o Meu Pluggy só atualiza a cada 24h, então não precisa de um agendador sofisticado.
- **Consequências:**
  - Quando o app sobe, ele confere se a última execução está atrasada e roda o que faltou.
  - Erros são registrados em log, e a próxima execução tenta de novo.
  - Webhooks da Pluggy (bloco G) podem disparar a sincronização fora do horário.
  - Com várias instâncias do app, seria preciso evitar execução duplicada (no self-hosted roda uma só).

### D-039: Tipos do front gerados com openapi-typescript + openapi-fetch
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os tipos TypeScript são gerados a partir do documento OpenAPI com **openapi-typescript**, e as chamadas à API usam o **openapi-fetch** (fetch tipado). Os hooks do TanStack Query são escritos à mão.
- **Alternativas consideradas:** orval (gera os hooks); NSwag; tipos escritos à mão.
- **Motivo:** é leve, cada hook fica visível e explicável, em vez de vir gerado, e o compilador acusa quando o contrato da API muda.
- **Consequências:** um script npm regenera os tipos a partir da API. Licenças (MIT, até onde se sabe): reconfirmar na instalação.

### D-040: Acesso a dados com o DbContext direto
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os services usam o `DbContext` do EF Core diretamente, sem camada de repository.
- **Alternativas consideradas:** repositories específicos por agregado; repository genérico.
- **Motivo:** o `DbContext` já implementa Repository e Unit of Work, e outra camada por cima só repassaria chamadas.
- **Consequências:** os testes de services e endpoints usam banco real (Testcontainers, bloco J), e as regras puras são testadas no Domain sem banco. Consultas reaproveitadas viram métodos de extensão sobre `IQueryable`.

### D-041: PostgreSQL
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o banco é **PostgreSQL**, acessado pelo EF Core com o provider Npgsql, em modo code-first com migrations.
- **Alternativas consideradas:** SQL Server.
- **Motivo:** roda nativo no Mac Apple Silicon, a imagem Docker é leve, é gratuito e sem limites para o self-hosted, e o provider Npgsql é maduro.
- **Consequências:** diferenças de tipos e funções em relação ao SQL Server (o EF Core esconde a maioria delas). Versão do PostgreSQL e da imagem: definir na etapa 1, conferindo as versões atuais.

### D-042: Nomes no banco em PascalCase (padrão do EF)
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** tabelas e colunas usam os nomes do C#, em PascalCase (`"Transactions"`, `"CreatedAt"`), sem conversão.
- **Alternativas consideradas:** snake_case com EFCore.NamingConventions ou configuração própria (recomendada: é o padrão do PostgreSQL).
- **Motivo:** nenhuma configuração extra, e os nomes ficam iguais aos do código.
- **Consequências:** no SQL escrito à mão (psql, clientes de banco, scripts de backup e manutenção), todo nome precisa de **aspas duplas**. Sem as aspas, o PostgreSQL converte para minúsculas e acusa que a tabela não existe.

### D-043: Dinheiro em decimal / numeric(18,2)
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** valores em dinheiro são `decimal` no C# e `numeric(18,2)` no banco, configurados com uma convenção global no EF (sem depender de anotação em cada propriedade). Arredondamento explícito em divisões: numa compra parcelada, **a diferença de centavos vai para a primeira parcela** (R$ 1.000 em 3x = 333,34 + 333,33 + 333,33).
- **Alternativas consideradas:** numeric(19,4); inteiro em centavos.
- **Motivo:** é exato e simples, e segue a regra 9 do CLAUDE.md.
- **Consequências:**
  - Moedas com 3 casas decimais (raras) não são suportadas.
  - Quantidades de investimento (cotas, v3) terão colunas próprias, com mais casas.
  - Na divisão em parcelas, os centavos são **truncados** e a sobra vai para a primeira. Arredondar cada parcela com `AwayFromZero`, como previsto antes, poderia deixar a primeira negativa (ajuste de 2026-12-02, decidido por recomendação). Nos outros cálculos, vale `MidpointRounding.AwayFromZero`.

### D-044: Datas: DateOnly para competência, timestamptz em UTC para instantes
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - A **data do lançamento**, que define o dia e o mês nos relatórios, é `DateOnly` no fuso **America/Sao_Paulo** (coluna `date`).
  - **Instantes** (CreatedAt, UpdatedAt, DeletedAt, hora exata de um Pix quando a fonte informar, última sincronização) são `DateTimeOffset` em UTC (coluna `timestamptz`).
- **Alternativas consideradas:** tudo em UTC, convertido nas consultas; hora local sem fuso.
- **Motivo:** uma compra às 23h30 do dia 31 cai no mês certo sem converter fuso nos relatórios.
- **Consequências:** na importação da Pluggy, cada data é convertida uma única vez para a data local de São Paulo. O "hoje" do app também é calculado no fuso de São Paulo, não no fuso do servidor.

### D-045: Chaves primárias Guid v7
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** as chaves primárias são `Guid` versão 7 (`Guid.CreateVersion7()`), geradas no app.
- **Alternativas consideradas:** int/bigint autoincremento; Guid v4.
- **Motivo:** não dá para adivinhar IDs na URL, o ID existe antes de salvar e, por ser ordenado no tempo, o índice não fragmenta.
- **Consequências:** IDs maiores (16 bytes) e ruins de ler na depuração. IDs externos (da Pluggy) ficam em colunas próprias, com índice único.

### D-046: Soft delete
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** excluir marca `DeletedAt`, e um filtro global do EF Core esconde os registros apagados.
- **Alternativas consideradas:** apagar de verdade + tabela de IDs ignorados; apagar de verdade.
- **Motivo:** a sincronização reconhece transações que o usuário apagou e **não as reimporta**, dá para ter "desfazer" e o histórico se preserva.
- **Consequências:**
  - Índices únicos (ex.: ID externo da Pluggy) incluem os apagados, ou são parciais, de propósito.
  - SQL escrito à mão precisa filtrar `"DeletedAt" IS NULL`.
  - A limpeza definitiva (se houver) fica para depois.

### D-047: Auditoria com CreatedAt/UpdatedAt automáticos
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** todas as entidades têm `CreatedAt` e `UpdatedAt`, preenchidos por um **interceptor do EF Core** em todo `SaveChanges`.
- **Alternativas consideradas:** histórico completo de mudanças; nada.
- **Motivo:** é simples, ninguém esquece de preencher e é útil para depurar a sincronização.
- **Consequências:** não registra *o que* mudou, só *quando*.

### D-048: Categorias padrão copiadas para cada usuário
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** quando a conta do usuário é criada, o app copia um conjunto de cerca de 15 categorias padrão (nome, ícone do Lucide e cor) para ele. Todas são editáveis e removíveis.
- **Alternativas consideradas:** categorias globais fixas via `HasData`; sem categorias padrão.
- **Motivo:** o usuário personaliza à vontade, o que combina com o `UserId` (D-006), e a primeira sincronização já tem onde encaixar as transações.
- **Consequências:**
  - A lista padrão fica no código, nos dois idiomas da D-027 (o nome é copiado no idioma do usuário no momento da criação).
  - Mudar um padrão depois não afeta quem já tem as categorias.
  - O mapeamento das categorias da Pluggy (bloco G) aponta para essas categorias.

### D-049: Backup em produção
- **Data:** 2026-12-02
- **Status:** decidida em 2026-12-03 (ver D-110)
- **Decisão:** `pg_dump` diário cifrado com age, guardado no servidor e copiado com rclone para o Google Drive (D-110).
- **Alternativas consideradas:** backup gerenciado pelo provedor; `pg_dump` agendado para um armazenamento externo.
- **Motivo:** depende de onde o app vai rodar.
- **Consequências:** o README do self-hosted precisa documentar como fazer backup.

### D-050: Login com ASP.NET Core Identity e sessão por cookie
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a autenticação usa o **ASP.NET Core Identity** (e-mail e senha, hash, bloqueio depois de várias tentativas). A sessão fica num **cookie** `HttpOnly`, `Secure` e `SameSite=Strict`.
- **Alternativas consideradas:** Identity + JWT; senha única numa variável de ambiente.
- **Motivo:** front e API estão na mesma origem (D-016), então o JavaScript nunca toca no token, o que limita o estrago de um XSS, e não há refresh token para gerenciar.
- **Consequências:**
  - Proteção contra CSRF: o SameSite=Strict cobre a maior parte, reforçado com antiforgery nas requisições que alteram dados.
  - As chaves da Data Protection precisam ser **persistidas** (volume ou banco). Sem isso, os cookies ficam inválidos a cada reinício do container.
  - Endpoints exatos (MapIdentityApi ou controllers próprios): decidir na etapa 4.

### D-051: 2FA por app autenticador no MVP; passkeys na v2
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o login tem **2FA por código TOTP** (Google Authenticator, 1Password etc.), com suporte nativo do Identity, e **códigos de recuperação**. Passkeys, com suporte nativo no Identity do .NET 10, entram na **v2**.
- **Alternativas consideradas:** passkey no MVP (o fluxo pronto é para Blazor; no React seria tudo à mão); só senha no MVP.
- **Motivo:** o app fica na internet com dados financeiros, e o 2FA protege contra senha vazada desde o primeiro deploy, com pouco código.
- **Consequências:** o MVP ganha a tela de ativar o 2FA (QR code) e o passo do código no login. Fonte sobre passkeys: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/passkeys

### D-052: Conta criada na configuração inicial, protegida por código
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** enquanto a instância não tem nenhum usuário, o app mostra a tela "Criar sua conta". Ela exige um **código de configuração**, gerado na primeira inicialização e mostrado no log do servidor (ou definido por variável de ambiente). Depois que a conta existe, o cadastro **fecha para sempre**.
- **Alternativas consideradas:** usuário criado por comando no servidor; cadastro aberto (contradiz a D-006); configuração inicial sem código.
- **Motivo:** a instalação continua simples, e ninguém consegue criar a conta antes do dono entre o deploy e o primeiro acesso.
- **Consequências:** o código nunca é salvo em texto puro e expira quando a conta é criada. Logs e README explicam onde encontrá-lo.

### D-053: Token pessoal para o atalho do iPhone
- **Data:** 2026-12-02
- **Status:** substituída por D-067 (o atalho do iPhone saiu do roadmap; este token só volta se o atalho voltar)
- **Decisão:** o usuário gera um **token pessoal** em Configurações, mostrado **uma única vez**. O banco guarda só o **hash** (SHA-256). O token tem escopo mínimo (**só criar lançamentos**), pode ser revogado, registra a data do último uso e é enviado no header `Authorization: Bearer`.
- **Alternativas consideradas:** chave fixa numa variável de ambiente; login com senha no atalho.
- **Motivo:** escopo mínimo e revogação, como pede o CLAUDE.md (seção 3, bloco F).
- **Consequências:** um esquema de autenticação a mais na API (handler próprio), com política de autorização por escopo. O endpoint usado pelo atalho entra no rate limiting (D-056).

### D-054: Segredos de integração em variáveis de ambiente
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** clientId e clientSecret da Pluggy, chave do Gemini e outros segredos ficam em **`dotnet user-secrets`** no desenvolvimento e em **variáveis de ambiente** na produção. Nenhum segredo vai para o banco, o repositório ou o front.
- **Alternativas consideradas:** guardar no banco, criptografados com a Data Protection API, editáveis por uma tela.
- **Motivo:** segue a regra 8 do CLAUDE.md, é simples e é o padrão de apps self-hosted.
- **Consequências:**
  - Trocar uma chave exige reiniciar o container.
  - O `itemId` do Meu Pluggy não é segredo e pode ficar no banco.
  - O `.gitignore` e o README listam as variáveis necessárias, sem os valores.

### D-055: Recuperação de acesso
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** três caminhos:
  1. **códigos de recuperação do 2FA**, gerados ao ativar o 2FA;
  2. **comando no servidor** que redefine a senha e o 2FA (ex.: `dotnet Finnanzze.Api.dll reset-access`), sempre disponível;
  3. **"esqueci minha senha" por e-mail**, disponível só quando a instância tiver envio de e-mail configurado (SMTP).
- **Alternativas consideradas:** só códigos + comando (recomendada); só e-mail.
- **Motivo:** o comando funciona sem depender de nenhum serviço externo, e o e-mail é mais confortável quando está disponível.
- **Consequências:**
  - O envio de e-mail depende do bloco I (canal de notificações).
  - **Confirmado no bloco I (2026-12-02):** a redefinição por e-mail troca a senha, mas **não desliga o 2FA**. Quem invadir o e-mail ainda não entra sem o código TOTP ou um código de recuperação. Se a senha e o celular forem perdidos juntos, só o comando no servidor resolve.
  - O link de redefinição expira rápido e é de uso único (token do Identity).

### D-056: Proteções HTTP básicas no MVP
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **Rate limiting** nativo do ASP.NET Core no login, no 2FA, no código de configuração e no texto rápido.
  - **Cabeçalhos de segurança:** CSP restritiva, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `frame-ancestors 'none'`.
  - **HTTPS com HSTS** em produção.
  - **Sem CORS**, porque é a mesma origem.
- **Alternativas consideradas:** só HTTPS.
- **Motivo:** cobre os ataques mais comuns (força bruta, XSS, clickjacking) com pouco código.
- **Consequências:**
  - A CSP proíbe scripts e estilos inline, o que afeta como o Vite e as bibliotecas de UI são configurados.
  - Onde o HTTPS termina (proxy reverso ou hospedagem): decidir no bloco L.

### D-057: LGPD e dados enviados a terceiros
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** cada instância guarda os dados de uma única pessoa, que é a própria dona da instância (D-003, D-006). Por isso não há tratamento de dados de terceiros que exija um programa de LGPD. O README documenta com transparência quais dados saem da instância: para a **Pluggy** (sincronização) e para o **Google** (Gemini, só as transações que chegam à IA, na v3).
- **Alternativas consideradas:** nenhuma; é uma consequência das decisões D-003, D-006 e D-012.
- **Motivo:** transparência com quem instalar o app.
- **Consequências:** se o modelo de uso mudar (multiusuário ou produto), esta decisão precisa ser revista.

### D-058: Duração da sessão com "Manter conectado"
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a tela de login tem a opção **"Manter conectado"**:
  - **marcada:** o cookie é persistente e dura **14 dias**, renovando com o uso (sliding expiration);
  - **desmarcada:** o cookie é de sessão e termina quando o navegador fecha.
- **Alternativas consideradas:** sempre 14 dias renováveis (recomendada); sessão curta de 1 dia.
- **Motivo:** permite escolher por dispositivo (ex.: um computador emprestado sem "manter conectado").
- **Consequências:** no PWA instalado no iPhone, o iOS decide quando "fecha" o app, então sem a opção marcada a sessão pode cair sem aviso. A tela de login deve deixar isso claro, ou sugerir marcar a opção no PWA.

### D-059: Lembrar o 2FA por 30 dias no dispositivo
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o passo do código 2FA tem a opção **"Não pedir o código neste dispositivo por 30 dias"**, usando o recurso nativo do Identity (cookie de dispositivo lembrado).
- **Alternativas consideradas:** pedir o código sempre.
- **Motivo:** no iPhone e no Mac do dono o código quase nunca é pedido, e num dispositivo novo ele sempre é exigido.
- **Consequências:** num dispositivo lembrado, quem souber a senha entra sem o código. "Sair de todos os dispositivos" e a troca de senha também esquecem os dispositivos lembrados.

### D-060: Sincronização agendada a cada 6h + webhook opcional
- **Data:** 2026-12-02
- **Status:** decidida (detalhada na D-113)
- **Decisão:** um `BackgroundService` (D-038) consulta a Pluggy **a cada 6 horas**. Se a instância tiver URL pública com HTTPS, um endpoint de **webhook** antecipa a sincronização para os eventos `transactions/created`, `transactions/updated`, `transactions/deleted`, `item/updated` e `item/error`.
- **Alternativas consideradas:** só agendada; só webhook.
- **Motivo:** funciona até numa instância sem acesso externo, e o webhook só acelera. O Meu Pluggy atualiza a cada 24h.
- **Consequências** (fatos verificados em 2026-12-02 em https://docs.pluggy.ai/docs/webhooks):
  - O webhook precisa responder 2XX **em até 10 segundos**. Por isso ele só valida o pedido e enfileira a sincronização, que roda depois.
  - A autenticidade é verificada pela assinatura **HMAC-SHA256** (`X-Pluggy-Signature`) e pelo `clientId` do payload.
  - A Pluggy tenta reenviar até 3 vezes. Localhost não é aceito.
  - O webhook é registrado no Dashboard da Pluggy.
  - O webhook funciona para itens do Meu Pluggy.

### D-061: Cliente HTTP tipado próprio para a Pluggy
- **Data:** 2026-12-02
- **Status:** decidida (datas, sinal e `providerId` conferidos com dados reais na D-111)
- **Decisão:** uma classe `PluggyClient` (HttpClient tipado, System.Text.Json) cobre só os endpoints necessários: `POST /auth`, `GET /items/{id}`, `GET /accounts`, `GET /v2/transactions` (cursor) e `GET /categories`. A `apiKey` fica em cache (ela vale 2h), e há retry em 429 (respeitando o `Retry-After`) e em erros 5xx.
- **Alternativas consideradas:** SDK oficial `Pluggy.SDK` (MIT, ativo, mas versão 0.x, Newtonsoft.Json, netstandard2.0, e não confirmei se usa o `/v2`).
- **Motivo:** cada chamada é entendida e testada, usa o `/v2` com cursor e System.Text.Json, e é bom material para entrevista.
- **Consequências** (fatos verificados em 2026-12-02 na documentação da Pluggy):
  - O `GET /transactions` antigo é **descontinuado em 31/12/2026**. Usar o `/v2/transactions`: até 500 por página, seguindo o `next` até vir nulo.
  - O ID de uma transação é **estável entre sincronizações** (PENDING → POSTED mantém o ID). A importação faz upsert pelo ID da Pluggy.
  - **Reconectar ou renovar cria um item novo, com IDs novos.** Na renovação, reconciliar por `providerId` e atributos (conta, data, valor, descrição) para não duplicar o histórico.
  - As datas vêm em ISO 8601 UTC, como `2021-04-12T00:00:00Z`. Converter para São Paulo mudaria o dia, então **a hipótese é ler só a parte da data**. Confirmar com dados reais antes de fixar (D-044).
  - O sinal dos valores: no cartão, positivo é gasto e negativo é pagamento. Na conta corrente, conferir com dados reais, usando o campo `type` (DEBIT ou CREDIT).
  - Limite: 360 requisições por minuto na maioria dos endpoints.
  - A biblioteca de resiliência (ex.: `Microsoft.Extensions.Http.Resilience`) é decidida na etapa 9, conferindo a licença.

### D-062: Aviso de expiração da autorização do Meu Pluggy
- **Data:** 2026-12-02
- **Status:** substituída em parte pela D-113 (o Meu Pluggy não informa a validade, D-111; os avisos de 30 e 7 dias continuam)
- **Decisão:** um job diário consulta o `consentExpiresAt` (`GET /items/{id}`) e avisa **30 e 7 dias antes** de expirar (banner no app e notificação, bloco I). O evento `item/error` e o erro `USER_AUTHORIZATION_EXPIRED` geram um **alerta vermelho** com o passo a passo da renovação.
- **Alternativas consideradas:** avisar só quando der erro.
- **Motivo:** depois que a autorização expira, as leituras voltam vazias sem dar erro até a próxima atualização, então sem aviso antecipado a perda é silenciosa.
- **Consequências:** a renovação é manual (refazer o "Connect Account" no Dashboard) e pode trocar o `itemId`. Por isso o app precisa de uma tela para informar o novo `itemId` (o `GET /v2/items` não funciona para o Meu Pluggy).

### D-063: Histórico da primeira importação escolhido na configuração
- **Data:** 2026-12-02
- **Status:** decidida (detalhada na D-113)
- **Decisão:** ao conectar o Meu Pluggy, o usuário escolhe quanto histórico importar: **1, 3, 6 ou 12 meses** (a Pluggy oferece até 12).
- **Alternativas consideradas:** 12 meses com revisão só do mês atual (recomendada); só a partir de hoje.
- **Motivo:** dá flexibilidade a quem instalar o app.
- **Consequências:** a opção padrão pré-selecionada e se transações de meses antigos entram na fila de revisão: decidir na etapa 9. A recomendação é revisar só o mês atual, para não começar com centenas de pendências.

### D-064: Mapeamento das categorias da Pluggy
- **Data:** 2026-12-02
- **Status:** decidida (a categoria vem no Meu Pluggy, confirmado na D-111)
- **Decisão:** uma tabela liga as categorias da Pluggy (`GET /categories`, hierárquica, com nomes em inglês e `descriptionTranslated` em português) às categorias padrão do usuário (D-048). Ela vem pré-preenchida e é editável nas configurações.
- **Alternativas consideradas:** ignorar as categorias da Pluggy; usar a árvore da Pluggy como categorias do app.
- **Motivo:** aproveita a classificação da Pluggy quando ela existir.
- **Consequências:** a documentação diz que o campo `category` da transação **pode exigir plano "Pro"**. **Confirmar com dados reais do Meu Pluggy antes de implementar.** Se vier vazio, esta etapa da D-007 é pulada e as regras e a revisão assumem.

### D-065: Regras de categorização criadas a partir das correções
- **Data:** 2026-12-02
- **Status:** decidida (detalhada na D-113)
- **Decisão:** quando o usuário muda a categoria de uma transação, o app oferece "Sempre usar <categoria> para descrições com <trecho>?". Existe também uma tela para criar, editar, ordenar e apagar regras.
- **Alternativas consideradas:** só a tela de regras; aprender sem perguntar.
- **Motivo:** as regras nascem do uso, sem esforço e sem regra errada criada em silêncio.
- **Consequências:** as regras são a primeira etapa da D-007. O formato (contém, começa com, conta, faixa de valor) e a prioridade entre regras ficam para a etapa 9.

### D-066: Janela de detecção de transferências: até 3 dias
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** na detecção de transferências entre contas próprias (D-011), uma saída e uma entrada de mesmo valor com **até 3 dias de diferença** viram sugestão de transferência.
- **Alternativas consideradas:** até 1 dia (recomendada); mesmo dia.
- **Motivo:** cobre TED e registros atrasados.
- **Consequências:** mais pares falsos possíveis (dois valores iguais sem relação), mas a confirmação é sempre do usuário (D-011). Com mais de um candidato, todos aparecem para escolha.

### D-067: Atalho do iPhone fora do roadmap
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o atalho do iPhone (automação de Apple Pay que enviaria cada compra para a API na hora) **sai do roadmap** e fica registrado só como ideia futura. A D-053 (token do atalho) é substituída, o bloco H da entrevista não é feito e a etapa 10 do roadmap sai.
- **Alternativas consideradas:** remover de vez (recomendada); manter no plano.
- **Motivo:** o autor não vai usar o atalho. Todo dado bancário vem da Pluggy.
- **Consequências:** compras no cartão aparecem só quando o Meu Pluggy atualizar (até ~24h). Menos superfície de ataque e menos código.

### D-068: Lançamentos manuais em qualquer conta, com junção automática
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - Os lançamentos manuais (D-028) são permitidos **em qualquer conta**.
  - Numa conta sincronizada pela Pluggy, o lançamento manual fica **provisório**.
  - Quando chega da Pluggy uma transação da mesma conta, com o **mesmo valor** e **data até 2 dias de diferença**, e houver **um único candidato**, os dois viram um só: ficam a categoria e a observação do usuário e os dados oficiais da Pluggy.
  - Com dois ou mais candidatos, vai para a revisão.
- **Alternativas consideradas:** lançamento manual só em contas sem Pluggy (recomendada: dispensa deduplicação); remover o lançamento manual; sempre pedir confirmação para juntar.
- **Motivo:** dá para lançar uma compra na hora em qualquer conta, sem duplicar.
- **Consequências:** a regra de junção fica no Domain (D-032), com testes para os casos de borda (dois candidatos, valores iguais em dias seguidos, parcelas). Um provisório que nunca casar fica sinalizado na revisão depois de alguns dias (prazo definido na etapa 9).

### D-069: Simulador de compras e de orçamento na v2
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** na **v2**, junto com o orçamento, entra um **simulador**:
  - **compras hipotéticas:** à vista ou parceladas, mostrando o efeito nas próximas faturas, no limite do cartão e no saldo projetado;
  - **mudanças no orçamento:** por categoria.
  
  Nada é gravado como lançamento real, a não ser que o usuário transforme o cenário em lançamento com um toque.
- **Alternativas consideradas:** parte no MVP (só compras parceladas); v3.
- **Motivo:** chega quando o orçamento já existe para ser simulado, e reaproveita a projeção de parcelas (D-009).
- **Consequências:** a projeção de parcelas e faturas do MVP precisa aceitar lançamentos hipotéticos sem gravá-los (cálculo no Domain, sem efeito no banco). Se cenários serão salvos: decidir na v2.

### D-070: Canais de notificação: avisos no app, push do PWA e e-mail
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** três canais:
  - **avisos dentro do app:** banner e lista de avisos, sempre disponíveis;
  - **Web Push do PWA:** chaves VAPID; no iPhone funciona com iOS 16.4+ e o app instalado na tela inicial, e no Mac pelo navegador;
  - **e-mail:** SMTP configurável por variáveis de ambiente.
- **Alternativas consideradas:** Telegram; WhatsApp (API da Meta: conta business, modelos aprovados e cobrança por conversa).
- **Motivo:** push e e-mail são gratuitos e não dependem de terceiros além do SMTP. O e-mail também habilita o "esqueci minha senha" (D-055).
- **Consequências:**
  - Chaves VAPID e credenciais SMTP ficam nas variáveis de ambiente (D-054).
  - A inscrição de push é por dispositivo e pode se perder, então o app oferece reativar.
  - Biblioteca de Web Push para .NET e provedor SMTP: decidir na implementação, conferindo a licença.
  - Se o SMTP não estiver configurado, o canal de e-mail fica indisponível na tela.

### D-071: Catálogo de avisos e fases
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os tipos de aviso são:

  | Aviso | Fase |
  |---|---|
  | Erro na sincronização | MVP |
  | Autorização do Meu Pluggy expirando (30 e 7 dias) ou expirada (D-062) | MVP |
  | Fatura fechando (com o valor atual) e fatura vencendo | MVP |
  | Login em dispositivo novo | MVP |
  | Resumo semanal | v2 |
  | Resumo mensal | v2 |
  | Pendências de revisão acima de N itens | v2 |
  | Gasto acima de R$ X | v2 |
  | Entrada recebida (opcionalmente acima de R$ X) | v2 |
  | Limite do cartão acima de X% | v2 |
  | Transferência para confirmar (D-011) | v2 |
  | Lançamento manual sem par depois de N dias (D-068) | v2 |
  | Orçamento em 80% e 100% por categoria; contas a pagar vencendo | v2 |

- **Alternativas consideradas:** só avisos dentro do app no MVP; tudo no MVP.
- **Motivo:** o que não pode falhar chega desde o MVP, e o resto entra com a v2.
- **Consequências:** os avisos são gerados por jobs (D-038) e por eventos da sincronização. Cada evento tem um código estável (ex.: `sync.failed`) e textos nos dois idiomas (D-027). Valores de limiar (R$ X, X%, N) são configuráveis por aviso.

### D-072: Preferências de notificação por aviso e por canal, no MVP
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** uma tela de preferências mostra cada tipo de aviso com **liga/desliga** e a escolha do canal: **só celular (push), só e-mail ou os dois**. Ela entra **no MVP**, já com o modelo final, e os avisos da v2 aparecem nela quando chegarem. **Todos os avisos podem ser desligados**, inclusive os críticos.
- **Alternativas consideradas:** tela só na v2; críticos sempre visíveis no app, com só os canais ajustáveis (recomendada).
- **Motivo:** controle total do usuário sobre o que recebe e onde.
- **Consequências:**
  - O modelo de dados é preferência por usuário × tipo de aviso × canal, mais o limiar quando houver. Fica junto com as outras preferências (D-022): no banco, com cache local.
  - Os avisos críticos vêm **ligados por padrão**, nos dois canais.
  - **Risco aceito:** dá para desligar sem querer o aviso de que a sincronização parou ou de que houve login num dispositivo novo. A tela mostra um alerta de confirmação antes de desligar um aviso crítico.

### D-073: Testes do back-end com xUnit v3 e AwesomeAssertions
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os testes .NET usam **xUnit v3**, com asserts do **AwesomeAssertions**.
- **Alternativas consideradas:**
  - frameworks: NUnit 5 (MIT); MSTest 4 (MIT);
  - asserts: Shouldly (BSD-3, v5 em preview); Assert do framework; FluentAssertions 8+ (licença comercial, descartado pela regra 10).
- **Motivo:** o xUnit é o framework mais usado em .NET moderno. O AwesomeAssertions tem a mesma API do FluentAssertions, muito presente no mercado, com licença livre.
- **Consequências:** licenças conferidas no NuGet em 2026-12-02 (xunit.v3 Apache-2.0, AwesomeAssertions Apache-2.0); reconferir na instalação. Nunca atualizar para o FluentAssertions 8+ por engano.

### D-074: Testes de integração com Testcontainers e PostgreSQL real
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - Os testes que tocam no banco sobem um **PostgreSQL real** com o **Testcontainers** (MIT).
  - O banco é limpo entre os testes com o **Respawn** (Apache-2.0).
  - A API é testada de ponta a ponta no servidor com o **WebApplicationFactory**.
- **Alternativas consideradas:** EF Core InMemory (desaconselhado pela Microsoft para testar acesso a dados); SQLite em memória.
- **Motivo:** testa o comportamento real do PostgreSQL (tipos, índices, filtros globais, soft delete) e combina com a D-040, que dispensa repository.
- **Consequências:** é preciso Docker rodando, localmente e no CI. Os testes de integração são mais lentos e ficam num projeto separado dos testes de unidade do Domain.

### D-075: TDD no Domain, sem meta de cobertura
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - As regras do **Domain** (parcelas e arredondamento, faturas e projeção, deduplicação, junção de lançamentos manuais, detecção de transferências, parser do texto rápido) são escritas **com o teste primeiro (TDD)**.
  - Endpoints e integrações ganham testes **logo depois, na mesma etapa**.
  - A cobertura é **medida e mostrada**, mas sem meta numérica.
- **Alternativas consideradas:** TDD em tudo; testes depois com meta de 80%.
- **Motivo:** TDD onde ele mais ajuda (regras com muitos casos de borda), sem incentivar testes que só cobrem linhas.
- **Consequências:** nenhuma etapa é concluída sem os seus testes (vale também para os commits pequenos da regra 7).

### D-076: Qualidade de código rigorosa no back-end
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** em todos os projetos .NET:
  - `Nullable` habilitado;
  - `TreatWarningsAsErrors`;
  - analisadores do .NET no nível mais recente (`AnalysisLevel`);
  - `.editorconfig` versionado;
  - `dotnet format --verify-no-changes` no CI.
- **Alternativas consideradas:** Nullable e `.editorconfig` sem warning como erro; o padrão do template.
- **Motivo:** o compilador pega problemas de null e código suspeito antes de rodar, e ligar isso depois sai caro.
- **Consequências:** é configurado uma vez num `Directory.Build.props` na raiz (etapa 1). Desligar uma regra exige justificativa no `.editorconfig`.

### D-077: Integrações externas testadas com HttpMessageHandler falso
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** nos testes, o HttpClient do `PluggyClient` (e depois do cliente do Gemini) recebe um **HttpMessageHandler falso**, que devolve **JSONs de exemplo** salvos no projeto de testes.
- **Alternativas consideradas:** mocks com NSubstitute; WireMock.Net.
- **Motivo:** testa o código real do cliente (serialização, paginação por cursor, cache da `apiKey`, retry) sem bibliotecas novas.
- **Consequências:**
  - Os JSONs de exemplo seguem a documentação da Pluggy e são ajustados quando os dados reais mostrarem diferenças (D-061, D-064).
  - Nenhum JSON de exemplo pode conter dados reais (regra 8 e bloco M).
  - O conector Sandbox da Pluggy serve para um teste manual de ponta a ponta, não para a suíte automática.

### D-078: Testes e verificação do front
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o front tem testes de componentes e hooks com **Vitest + React Testing Library**, e **ESLint + Prettier** verificados no CI.
- **Alternativas consideradas:** só ESLint e Prettier.
- **Motivo:** é o padrão do ecossistema Vite e testa o comportamento como o usuário vê.
- **Consequências:** licenças (MIT, até onde se sabe): reconfirmar na instalação. Prioridade de teste: formatação de valores e datas (D-027), painel rápido e texto rápido, e componentes de parcelas e categorias.

### D-079: Testes E2E com Playwright na v2
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** na **v2**, testes **Playwright** cobrem os fluxos críticos: configuração inicial, login com 2FA, novo lançamento e tela inicial.
- **Alternativas consideradas:** já no MVP; não fazer.
- **Motivo:** protege o que mais importa quando a interface estabilizar, sem pesar no MVP.
- **Consequências:** o MVP sai sem E2E, e as suítes de unidade e de integração são a rede de segurança. Licença do Playwright (Apache-2.0, até onde se sabe): reconfirmar.

### D-080: Ambiente de desenvolvimento
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **Máquina:** Mac com Apple Silicon (ARM64).
  - **Docker:** **OrbStack** (gratuito para uso pessoal).
  - **Editor:** **VS Code + C# Dev Kit**.
  - **Comandos do dia a dia:** **Makefile** (`make db-up`, `make dev`, `make test`, `make migration name=...`, `make types`).
  - **Como roda localmente:** o **docker-compose sobe só o PostgreSQL**. A API roda com `dotnet watch` e o front com o servidor do Vite, com proxy para a API (D-016).
- **Alternativas consideradas:**
  - Docker: Docker Desktop; Colima;
  - editor: Rider + VS Code; só Rider;
  - comandos: `just`; scripts shell + npm;
  - execução local: .NET Aspire; tudo no compose.
- **Motivo:**
  - O OrbStack é leve no Apple Silicon e funciona com o Testcontainers sem ajuste.
  - O VS Code já está instalado e é o melhor para a parte de TypeScript.
  - O `make` já vem no Mac e no Linux.
  - O compose só com o banco mantém o hot reload e a depuração direta.
- **Consequências:**
  - **Licença do OrbStack:** se esta máquina for usada para trabalho ou freelance, é preciso pagar a licença ou trocar para Docker Desktop ou Colima. Fonte: https://docs.orbstack.dev/licensing
  - **Versões fixadas no repositório (etapa 1):**
    - .NET: SDK 10.0.301 instalado, fixado num `global.json`;
    - Node: v26 instalado, fixado num `.nvmrc` e em `engines` no `package.json`, em LTS desde 28/10/2026, com suporte até 30/04/2029 (verificado em 2026-12-02 no calendário oficial do Node).
  - O comando `code` não está no PATH. Instalar pelo VS Code (Command Palette → "Shell Command: Install 'code' command in PATH"), se for útil.
  - O compose de desenvolvimento é diferente do compose de produção para o self-hosted (bloco L).

### D-081: Repositório público, sem a pasta .claude/
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - O repositório no GitHub é **público desde o primeiro commit**.
  - A pasta **`.claude/` não é versionada** (fica no `.gitignore`).
  - O `docs/decisoes.md` é versionado, mas **revisado antes do primeiro commit público**, para trocar detalhes pessoais por termos genéricos.
- **Alternativas consideradas:** privado agora e público depois; privado; versionar o CLAUDE.md com termos genéricos (recomendada); versionar tudo como está.
- **Motivo:** o objetivo é o portfólio (histórico de commits e PRs visível), e as instruções pessoais ficam só na máquina do autor.
- **Consequências:**
  - Cuidado total com segredos e dados pessoais desde o primeiro commit (regra 8, D-054).
  - O CLAUDE.md não acompanha clones em outras máquinas. Manter uma cópia de segurança fora do repositório.
  - O `.claude/launch.json` também fica fora.
  - O README menciona o uso de IA (bloco N) sem depender do CLAUDE.md.

### D-082: Fluxo Git com branch e PR por etapa, CI no GitHub Actions
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - Cada etapa nasce numa **branch** (ex.: `feat/etapa-2-dominio`) e vira um **PR pequeno**, que o autor revisa e mescla na `main`.
  - O **GitHub Actions** roda em todo PR e push na `main`: build, testes (inclusive Testcontainers), `dotnet format`, ESLint/Prettier e testes do front.
  - As mensagens seguem os **Conventional Commits em inglês** (ex.: `feat(transactions): add installment projection`).
- **Alternativas consideradas:** trunk-based (direto na `main`); Conventional Commits em português; mensagens livres.
- **Motivo:** é o fluxo de empresa, o histórico de PRs vale como portfólio e o CI barra erros antes da `main`. Inglês combina com o código (D-033).
- **Consequências:**
  - Proteção da `main` (exigir CI verde): configurar na etapa 1.
  - O Claude nunca faz push sem pedido (regra 7).
  - O GitHub Actions é ilimitado em repositório público.

### D-083: Entrega por imagem Docker no GHCR, atualização por comando
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a cada merge na `main`, o GitHub Actions gera a **imagem Docker** do app (API + front compilado) e publica no **GitHub Container Registry**. No servidor, a atualização é manual: `docker compose pull && docker compose up -d`.
- **Alternativas consideradas:** deploy automático por SSH; build no próprio servidor.
- **Motivo:** quem instalar o app self-hosted usa a mesma imagem, e o autor controla quando atualizar.
- **Consequências:**
  - Dockerfile em vários estágios (Node para o front, SDK .NET para a API, runtime enxuto no final).
  - Imagem multi-arquitetura (amd64 + arm64) para servir VPS ARM e x86.
  - As migrations rodam na subida do app ou por comando: decidir na etapa 1 ou de deploy.

### D-084: Hospedagem: Oracle Cloud (OCI) Always Free
- **Data:** 2026-12-02
- **Status:** decidida (provedor); modo de acesso adiado para a etapa de deploy
- **Decisão:**
  - **Formato:** um servidor Linux com Docker Compose (app + PostgreSQL + proxy).
  - **Provedor:** **Oracle Cloud Infrastructure (OCI), plano Always Free**, escolhido pelo autor.
  - **Acesso:** público (Caddy) ou privado (Tailscale): decidir na mesma etapa.
- **Alternativas consideradas** (pesquisa de 2026-12-02):
  - **Render grátis:** descartado. O app dorme depois de 15 min sem acesso, e o Postgres grátis expira.
  - **Oracle Always Free (escolhida):** grátis, mas com risco de recuperação de instâncias ociosas e limites reduzidos pela metade em junho de 2026 (detalhes nas consequências).
  - **Hetzner CAX11:** cerca de €6,50/mês depois dos aumentos de 2026 (a confirmar).
  - **Computador em casa:** um PC comum ligado 24h gasta de 60 a 100 W (estimados em R$ 35 a 70/mês de energia), então foi descartado por custo. Um notebook antigo ou um Raspberry Pi seria viável.
- **Motivo:** não tem mensalidade, que era um requisito do projeto. Como o app roda igual em qualquer servidor com Docker, dá para trocar de provedor se a Oracle não servir.
- **Consequências:**
  - As contas de nuvem, domínio e serviços ficam **no nome do próprio autor**, nunca de terceiros (controle e recuperação de acesso).
  - Com acesso privado via Tailscale, o webhook da Pluggy (D-060) não funciona, mas a sincronização a cada 6h continua.
  - **Fatos verificados na documentação da Oracle em 2026-12-02 (reconfirmar na etapa de deploy):**
    - **Limite da VM ARM (A1.Flex):** 2 OCPUs e 12 GB de RAM no total. Até junho de 2026 eram 4 OCPUs e 24 GB.
    - **Outros limites:** 200 GB de disco, 5 backups de volume, 20 GB de Object Storage e 10 TB de saída por mês.
    - **Instância ociosa:** a Oracle pode recuperá-la quando, num período de 7 dias, **todas** as condições valem: CPU (percentil 95), rede e, nas A1, memória abaixo de 20%.
    - **Região:** a VM gratuita só pode ser criada na região principal (home region) da conta, e pode faltar capacidade ("out of host capacity").
    - **Cadastro:** pede celular e, na maioria dos casos, cartão de crédito, que não é cobrado sem upgrade.
    - **Fim do teste de 30 dias:** se as VMs A1 somarem mais que o limite gratuito, todas são desativadas e depois apagadas.
  - **Atualização de 2026-12-02 (cadastro no Brasil):** o formulário do Free Tier só oferecia o tipo de conta **Corporate**. Um relato no fórum da Oracle diz que, nesse tipo, o CNPJ é obrigatório e o CPF é recusado. Não há anúncio oficial encontrado, e a documentação ainda cita CPF. **Reavaliar na etapa de deploy e não contar com a Oracle.** Fonte: https://community.oracle.com/customerconnect/discussion/985717/free-tier-signup-in-brazil-only-corporate-customer-type-individual-missing
  - **Não confirmado:** se dá para trocar a região principal depois; idade mínima; se cartão de débito ou virtual é aceito; se a VM A1 inclui IPv4 público; se a recuperação para ou apaga a instância; se contas Pay As You Go escapam dela.
  - **Proposta para a etapa de deploy:** criar uma VM pequena (ex.: 1 OCPU e 4 GB), em que o uso normal de .NET + PostgreSQL deve passar de 20% da memória. É uma hipótese, a medir no servidor.
  - **O backup precisa ficar fora da Oracle** (ou ter uma cópia fora), porque a instância ou a conta podem ser perdidas. Isso condiciona a D-049.
  - Fontes:
    - https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier.htm
    - https://infoq.com/news/2026/07/oracle-cloud-free-tier-limits/
    - https://render.com/free
    - https://docs.oracle.com/iaas/Content/FreeTier/resourceref.htm
    - https://docs.hetzner.com/general/infrastructure-and-availability/price-adjustment/

### D-085: HTTPS com Caddy, se o acesso for público
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** se a instância ficar pública, o HTTPS é feito pelo **Caddy** como proxy reverso, com certificado Let's Encrypt automático. Se o acesso for privado (Tailscale, D-084), o HTTPS vem do próprio Tailscale e o Caddy é dispensável.
- **Alternativas consideradas:** Cloudflare Tunnel (o HTTPS termina na Cloudflare, que conseguiria ver o tráfego); Nginx + Certbot.
- **Motivo:** configuração mínima, renovação automática, e o tráfego só é decifrado no próprio servidor.
- **Consequências:** portas 80 e 443 abertas no modo público, protegidas pelas D-056. Licença do Caddy (Apache-2.0, até onde se sabe): reconfirmar.

### D-086: Domínio
- **Data:** 2026-12-02
- **Status:** adiada (decidir na etapa de deploy)
- **Decisão:** ainda não tomada. Só é necessário no modo de acesso público.
- **Alternativas consideradas:** domínio próprio (.com.br no registro.br, preço a confirmar); subdomínio gratuito.
- **Motivo:** depende do modo de acesso (D-084).
- **Consequências:** precisa estar resolvido antes de configurar o HTTPS e o webhook.

### D-087: Logs estruturados com Serilog
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** a API escreve logs estruturados em **JSON** na saída do container com o **Serilog**, e o Docker faz a rotação. O código usa só a interface `ILogger` do .NET.
- **Alternativas consideradas:** `ILogger` nativo em JSON; OpenTelemetry com painel (overengineering para um usuário só).
- **Motivo:** é muito usado no mercado .NET, e o custo é baixo.
- **Consequências:**
  - Licença Apache-2.0, conferida no NuGet em 2026-12-02; reconfirmar na instalação.
  - O `Serilog.AspNetCore` acompanha a versão do .NET: conferir a 10.x para o .NET 10.
  - A rotação precisa ser configurada no compose, porque o Docker não limita os logs por padrão.

### D-088: Erros investigados por histórico no app e logs
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** uma tela mostra o **histórico de sincronizações** (início, fim, quantidade importada e código do erro). Cada erro da API traz um **ID de rastreio**, que aparece na mensagem e nos logs.
- **Alternativas consideradas:** Sentry; só logs.
- **Motivo:** nenhum dado sai do servidor.
- **Consequências:** uma entidade para as execuções de sincronização, que também serve à D-038 (última execução). Erros do front não são coletados. Erros fora da sincronização exigem abrir os logs.

### D-089: Health checks e Healthchecks.io
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o app expõe **`/health`** (app e banco) para o Docker e avisa o **Healthchecks.io** depois de cada sincronização bem-sucedida. Se o aviso não chegar no prazo, o serviço manda um e-mail.
- **Alternativas consideradas:** monitor de URL (exige acesso público); só health checks locais.
- **Motivo:** se o servidor cair ou a VM for recuperada (D-084), o próprio app não consegue avisar. O ping sai do servidor, então funciona também com acesso privado.
- **Consequências:**
  - O ping não leva nenhum dado financeiro.
  - A URL do ping é segredo: fica em variável de ambiente (D-054) e é **opcional** em cada instância.
  - O `/health` não expõe detalhes internos.
  - O plano gratuito de 20 checks vem de fontes de terceiros; conferir em https://healthchecks.io/pricing na etapa de deploy.

### D-090: Nenhum dado sensível nos logs, verificado por teste
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os logs levam **só campos permitidos**: IDs internos, contagens, durações e códigos de erro. Nunca o corpo de requisições ou respostas, valores, descrições, e-mail, tokens ou credenciais. Um **teste automático** roda os fluxos principais com dados marcados e falha se algum aparecer nos logs.
- **Alternativas consideradas:** mascarar dados sensíveis; só disciplina.
- **Motivo:** a regra é verificada no CI, em vez de depender de memória.
- **Consequências:**
  - O `EnableSensitiveDataLogging` do EF Core fica desligado.
  - Mensagens de exceptions de terceiros podem conter dados: cuidar disso no handler global (D-034).
  - O `PluggyClient` não registra cabeçalhos nem corpo.
  - O teste cobre os fluxos escolhidos, e não todos os caminhos possíveis.

### D-091: README em inglês, com versão em português
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** `README.md` em inglês e `README.pt-BR.md` em português, com link entre eles. Conteúdo: prints e GIF, diagrama de arquitetura em **Mermaid**, como instalar e rodar, resumo das decisões, uso de IA e dados enviados a terceiros (D-057).
- **Alternativas consideradas:** README só em português; só em inglês; diagrama em imagem (Excalidraw ou draw.io); imagem e Mermaid juntos.
- **Motivo:** alcança recrutadores daqui e de fora. O diagrama em texto é atualizado no mesmo PR do código.
- **Consequências:** toda mudança no README é feita nos dois arquivos. Prints e GIF usam só dados fictícios (D-095).

### D-092: Licença MIT
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o código é publicado com a licença **MIT**.
- **Alternativas consideradas:** AGPL-3.0; sem licença (contradiz a D-003, porque ninguém poderia usar o código legalmente).
- **Motivo:** é curta, conhecida e permite que outras pessoas instalem o app.
- **Consequências:** o arquivo `LICENSE` entra no primeiro commit. Alguém pode fazer uma versão fechada e comercial. As fontes (OFL, D-025) e as bibliotecas mantêm as próprias licenças e avisos.

### D-093: Transparência sobre o uso de IA
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o README tem uma seção que explica o que o autor decidiu, o que a IA escreveu e como o código foi revisado. Os commits feitos com IA mantêm a linha `Co-Authored-By`.
- **Alternativas consideradas:** seção sem coautoria nos commits; uma frase no README.
- **Motivo:** a história contada na entrevista fica coerente com o repositório.
- **Consequências:** a seção descreve o que aconteceu de fato, sem aumentar nem diminuir o papel de ninguém. Código escrito só pelo autor não leva a linha.

### D-094: Registro de decisões em arquivo único, com resumo no README
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o `docs/decisoes.md` continua em arquivo único, em português, com um **índice no topo** e revisado antes do primeiro commit público (D-081). O README resume em inglês de **6 a 8 decisões** importantes.
- **Alternativas consideradas:** um ADR em inglês por decisão de arquitetura; não publicar.
- **Motivo:** pouco trabalho, e o recrutador lê só o essencial.
- **Consequências:** o índice é criado na revisão da etapa 1. O registro completo fica só em português.

### D-095: Modo demo com dados fictícios desde cedo
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** um comando sobe o app com **dados fictícios**, sem Pluggy. Os dados nascem com o primeiro modelo de lançamentos e crescem a cada etapa.
- **Alternativas consideradas:** demo online pública; só prints e GIF; criar os dados só na etapa do README.
- **Motivo:** qualquer pessoa testa em minutos, e o autor desenvolve telas e gráficos com dados realistas antes da integração.
- **Consequências:** os dados nunca são copiados do extrato real. O modo demo só funciona com configuração explícita e nunca grava num banco que já tenha usuário. Se houver um login de demonstração, ele só existe nesse modo.

### D-096: Autoria do código
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o **Claude escreve todo o código** e os testes. O autor decide, revisa e aprova cada parte antes do commit.
- **Alternativas consideradas:** dividir por tipo de código (recomendada); o autor escreve e o Claude orienta.
- **Motivo:** escolha do autor.
- **Consequências:** o README descreve isso com transparência, e os commits levam `Co-Authored-By` (D-093). O projeto treina explicar código, mas não escrever.

### D-097: Ritmo e nível das explicações
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** cada etapa é dividida em partes de **cerca de 15 minutos de revisão**: plano, ok do autor, código, explicação e commit. O que aparece **pela primeira vez** é explicado linha a linha, com as alternativas descartadas. O que se repete ganha um **resumo por bloco**, e o autor pode pedir mais.
- **Alternativas consideradas:** partes de 30 a 45 minutos; etapa inteira de uma vez; linha a linha sempre; explicar só quando pedido.
- **Motivo:** a revisão é o principal momento de aprendizado, e a atenção vai para o que é novo.
- **Consequências:** a regra 4 do CLAUDE.md foi ajustada.

### D-098: Sem exercícios nem perguntas ao fim das etapas
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** as etapas terminam sem exercício e sem perguntas de entrevista.
- **Alternativas consideradas:** perguntas de entrevista (recomendada); perguntas e exercício opcional.
- **Motivo:** escolha do autor, com foco em entregar.
- **Consequências:** **risco aceito:** com a D-096, nada verifica se o autor consegue defender o projeto numa entrevista, que é o objetivo da seção 1 do CLAUDE.md. Pode ser revista a qualquer momento.

### D-099: Identidade dos commits e arquivos versionados
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** os commits usam o **nome e sobrenome** do autor e o **e-mail noreply do GitHub**, configurados só neste repositório. A licença usa o mesmo nome. A pasta `prototipos/` é versionada, com nomes de bancos genéricos, e `docs/entrevista.md` **não é versionado**.
- **Alternativas consideradas:** e-mail pessoal; só o primeiro nome; usuário do GitHub; versionar também a entrevista; não versionar nenhum dos dois.
- **Motivo:** liga o projeto ao autor sem expor o e-mail pessoal, que é difícil de apagar de um histórico público.
- **Consequências:** `docs/entrevista.md` entra no `.gitignore`, junto com `.claude/`, e precisa de cópia de segurança fora do repositório.

### D-100: Estrutura da solution e versões
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **SDK:** .NET **10.0.404**, fixado no `global.json`, aceitando versões 10.0.x mais novas.
  - **Pastas:** `src/` (Finnanzze.Domain e Finnanzze.Api), `tests/` (testes .NET) e `web/` (React).
  - **Pacotes:** versões centralizadas num `Directory.Packages.props`.
  - **Executor de testes:** VSTest.
- **Alternativas consideradas:** SDK 10.0.301; `backend/` e `frontend/`; tudo na raiz; versão em cada projeto; Microsoft.Testing.Platform.
- **Motivo:** começa com as correções mais recentes, segue um formato comum em projetos .NET e deixa a revisão de licenças num lugar só.
- **Consequências:** substitui a versão do SDK citada na D-080. Para o .NET 10, os pacotes do ASP.NET Core ficam na linha 10.0.x, mesmo havendo a 11. O pacote `xunit.v3` 4.x ativa o Microsoft.Testing.Platform, que o SDK do .NET 10 não aceita junto com o VSTest; por isso o projeto usa a variante oficial `xunit.v3.mtp-off` (Apache-2.0).

### D-101: Execução contínua, com paradas só no que importa
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:** o Claude segue as partes do roadmap aprovado **sem pedir ok a cada uma**. Ele para quando houver uma decisão importante, um risco ou algo que só o autor possa fazer. Escolhas pequenas são tomadas e registradas como "decidida por recomendação".
- **Alternativas consideradas:** plano e ok a cada parte (D-097).
- **Motivo:** escolha do autor, para avançar mais rápido.
- **Consequências:** muda a D-097 e a D-096 no que diz respeito à aprovação antes do commit. Os commits continuam pequenos e explicados, e a revisão do autor acontece no PR. **Push, publicação e criação de contas continuam exigindo pedido.**

### D-102: Escolhas técnicas da etapa 1
- **Data:** 2026-12-02
- **Status:** decidida por recomendação
- **Decisão:**
  - **PostgreSQL 18.7** no ambiente local, aceitando conexões só da própria máquina.
  - **TypeScript 6.0** no front, e não o 7.
  - **ESLint e Prettier** no lugar do oxlint, que agora vem no modelo do Vite (mantém a D-078).
  - **Portas locais:** API em 5080, front em 5173, banco em 5432. A API usa o prefixo `/api`, e o Vite encaminha `/api` e `/health` para ela.
  - **Teste de arquitetura:** falha se o Domain depender de algo além da biblioteca base do .NET (D-032).
- **Alternativas consideradas:** PostgreSQL 19 (lançado em 19/11/2026); TypeScript 7 com oxlint.
- **Motivo:** o PostgreSQL 18 é mais maduro e tem suporte até 14/11/2030. O `typescript-eslint` 8.74 só aceita TypeScript abaixo da 6.1.
- **Consequências:** migrar para o TypeScript 7 quando o `typescript-eslint` der suporte. O compose local foi testado em 2026-12-02: o banco sobe, os dados sobrevivem a um reinício e a porta não fica acessível pela rede.

### D-103: Modelo de lançamentos e transferências
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **Sinal:** o valor do lançamento tem sinal. Entrada é positiva e saída é negativa.
  - **Transferência:** dois lançamentos, um em cada conta, unidos por um registro de transferência.
  - **Categorias:** um nível no MVP. Subcategorias ficam no plano futuro.
  - **Tags:** v2.
- **Alternativas consideradas:** valor positivo com tipo; transferência num registro só; dois níveis de categoria já no MVP; tags no MVP; não ter tags.
- **Motivo:** o saldo vira uma soma simples, e detectar uma transferência (D-011) só cria a ligação, sem mexer nos dados do banco.
- **Consequências:**
  - Cada origem de dados é convertida para o sinal do app na importação (a Pluggy usa outro no cartão, D-061).
  - Os relatórios ignoram lançamentos que fazem parte de uma transferência.
  - Decidido por recomendação: a conta guarda um **saldo inicial**, porque o histórico importado não começa do zero; e a categoria é de **gasto ou de receita**.

### D-104: Comportamento da API
- **Data:** 2026-12-02
- **Status:** decidida por recomendação
- **Decisão:**
  - **Dono dos dados:** toda consulta tem um filtro pelo usuário atual. Até a autenticação existir, um usuário fixo é usado **só em desenvolvimento**; fora dele, a API recusa.
  - **Conta com lançamentos** não pode ser excluída.
  - **Excluir uma categoria** deixa os lançamentos dela sem categoria, para revisão.
  - **Lançamento de uma transferência** não pode mudar de valor. Excluir um dos lados desfaz a transferência.
  - **Tipo e moeda da conta**, e o tipo da categoria, não mudam depois da criação.
  - **Lista de lançamentos** por período, conta e categoria, com até 100 por página.
  - **Campos desconhecidos** no JSON são recusados.
- **Alternativas consideradas:** excluir a conta com os lançamentos; impedir a exclusão de categoria em uso; fazer a autenticação antes da API.
- **Motivo:** nenhuma exclusão apaga histórico em silêncio, e os dois lados de uma transferência nunca divergem.
- **Consequências:** a etapa 5 troca o usuário fixo pelo usuário autenticado sem mudar os services. Pacotes adicionados, com a licença conferida no NuGet: FluentValidation 12.2 (Apache-2.0), Microsoft.AspNetCore.OpenApi 10.0.15 (MIT), Scalar 3.4 (MIT), Serilog.AspNetCore 10.0 e Serilog.Formatting.Compact 3.0 (Apache-2.0).

### D-105: Detalhes da autenticação
- **Data:** 2026-12-02
- **Status:** decidida por recomendação
- **Decisão:**
  - **Endpoints:** controllers próprios em `/api/auth`, e não o `MapIdentityApi`, que deixa o cadastro aberto e não conhece o código de configuração (D-052).
  - **Senha:** mínimo de 12 caracteres, sem símbolos obrigatórios. Cinco erros bloqueiam a conta por 15 minutos.
  - **Limite de tentativas:** 10 por minuto por endereço IP no login, na configuração inicial, no 2FA e na troca de senha.
  - **2FA:** opcional, ligado só depois de um código válido. Desligar exige a senha.
  - **Chaves de criptografia:** numa pasta persistente fora do banco (`DataProtection:KeysPath`). Em produção, o app não sobe sem ela.
  - **Segredo do 2FA e códigos de recuperação:** criptografados no banco.
  - **Código de configuração:** aparece no log na primeira visita, e muda a cada início, a não ser que `Setup:Code` esteja configurado. É a única exceção à D-090.
  - **Sessões em outros dispositivos:** terminam em até 1 minuto depois de "sair de todos" ou da troca de senha.
  - **Comandos:** `seed-demo` cria uma conta de demonstração com senha aleatória. `reset-access` cria uma senha nova e desliga o 2FA.
- **Alternativas consideradas:** `MapIdentityApi`; símbolos obrigatórios na senha; 2FA obrigatório; chaves no banco; conferir a sessão a cada requisição.
- **Motivo:** o backup do banco sai do servidor (D-084). Com as chaves dentro dele, um backup vazado permitiria forjar um login.
- **Consequências:**
  - O deploy precisa de um volume para as chaves. Perdê-lo encerra as sessões e torna o 2FA ilegível; o `reset-access` resolve.
  - Atrás de um proxy, o IP de quem acessa precisa ser repassado, senão o limite vale para todos juntos (etapa 11).
  - Quem souber o e-mail consegue bloquear a conta por 15 minutos, e a resposta de bloqueio revela que ela existe.
  - Substitui o usuário fixo de desenvolvimento da D-104. Pacote novo: Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15 (MIT).

### D-106: Bibliotecas e padrões do front
- **Data:** 2026-12-02
- **Status:** decidida por recomendação
- **Decisão:**
  - **Contrato da API:** `web/openapi.json` fica no repositório, e um teste falha se ele divergir da API. O `make types` atualiza o arquivo e os tipos.
  - **openapi-typescript com TypeScript 6:** o pacote pede a versão 5, então um `overrides` no `package.json` aceita a 6. Testado.
  - **PWA:** service worker escrito à mão, sem biblioteca.
  - **Textos:** um arquivo por idioma, e o build falha se um texto existir em só um deles.
  - **Texto rápido:** devolve uma sugestão para confirmar, e nada é salvo sem o toque do usuário. Sem sinal, é gasto; com "+", é entrada.
  - **Categorias mais usadas:** as 6 mais usadas nos últimos 90 dias.
- **Alternativas consideradas:** vite-plugin-pwa; tipos escritos à mão; salvar direto do texto rápido.
- **Motivo:** menos dependências, e o compilador acusa quando o front e a API divergem.
- **Consequências:** licenças conferidas no npm em 2026-12-02: Tailwind, shadcn/ui, `cn` (do autor do shadcn), Radix, TanStack Query, i18next, react-i18next, openapi-fetch, openapi-typescript e React Router (MIT); Lucide e qrcode.react (ISC); class-variance-authority (Apache-2.0); fontes (OFL-1.1).

### D-107: Cartões, faturas e parcelas
- **Data:** 2026-12-02
- **Status:** decidida
- **Decisão:**
  - **Fechamento:** a compra feita no dia do fechamento entra na **próxima** fatura.
  - **Faturas:** um registro por fatura, com o próprio fechamento e vencimento.
  - **Saldo do cartão:** soma até hoje. O **limite usado** inclui as parcelas que ainda vão cair.
  - **Excluir compra parcelada:** o app pergunta se é a compra inteira ou só as parcelas futuras.
- **Alternativas consideradas:** compra na fatura que fecha; regra configurável por cartão; faturas calculadas na hora; saldo com tudo o que se deve; excluir sempre a compra inteira ou só a parcela tocada.
- **Motivo:** os bancos mudam datas de um mês para outro, e o registro permite ajustar, marcar pagamento e ligar à fatura oficial da Pluggy.
- **Consequências** (decididas por recomendação):
  - Mudar o dia de fechamento só muda as faturas que ainda não fecharam.
  - A parcela conta como **cobrada** quando a fatura dela fecha, mesmo sem pagamento registrado.
  - Uma compra que já começou é lançada com a data original, e as parcelas passadas entram nas faturas passadas.
  - Valor e data de uma parcela não mudam sozinhos. Categoria e descrição mudam.
  - O pagamento da fatura é uma transferência ligada a ela (D-008), e pode ser parcial.
  - Cada parcela vai para a fatura seguinte à da parcela anterior, e não só pela data. Num mês curto, a data da parcela pode cair no dia do fechamento e juntar duas parcelas na mesma fatura.
  - O gráfico mostra a última fatura fechada, a aberta e as próximas que já têm algum valor. As futuras vazias ficam de fora.
  - A demo traz o cartão configurado, as faturas vencidas pagas, a última fechada a pagar e uma compra parcelada em andamento.
  - A regra do dia do fechamento não foi confirmada com o banco do autor. Conferir com os dados da Pluggy (etapa 2).

### D-108: Tela inicial e resumo do mês
- **Data:** 2026-12-03
- **Status:** decidida
- **Decisão:**
  - **Compra no cartão:** conta no resumo na data da compra, e cada parcela no mês dela. O pagamento da fatura não conta, porque é transferência (D-008).
  - **Recharts:** instalado nesta etapa, para o gráfico da projeção das faturas na tela inicial.
  - **Barra do celular:** Início, Lançamentos, +, Cartões e Configurações. Contas e Categorias continuam dentro de Configurações.
- **Alternativas consideradas:** contar a compra quando a fatura é paga; deixar o Recharts para a v2 e fazer só barras em CSS; um item "Mais" com menu, como no protótipo.
- **Motivo:** o resumo mostra quando o dinheiro foi gasto, e o modelo já guarda a data da compra. O autor preferiu ter o Recharts desde já.
- **Consequências** (decididas por recomendação):
  - Transferências não entram em entradas nem saídas.
  - Estorno numa categoria de gasto abate as saídas (D-010). Entrada sem categoria conta como entrada.
  - O resumo vai só até hoje: parcelas futuras do mês ainda não contam.
  - A comparação usa o mês anterior até o mesmo dia.
  - O aviso de revisão conta os lançamentos sem categoria do mês. A revisão completa chega com a Pluggy (etapa 9).
  - O resumo soma só contas em real (BRL), porque não há conversão de moeda (D-005).
  - A tela inicial vira a página `/`, e Lançamentos vai para `/transactions`.
  - A tela de Cartões mantém as barras em CSS, porque lá cada barra é um botão que abre a fatura.
  - O app fica mais pesado. Cada tela passa a carregar só quando é aberta.

### D-109: Notificações, e-mail e recuperação de senha
- **Data:** 2026-12-03
- **Status:** decidida
- **Decisão:**
  - **Web Push:** biblioteca Lib.Net.Http.WebPush (MIT). No .NET 10 ela usa a criptografia nativa, sem BouncyCastle.
  - **E-mail:** MailKit (MIT), por SMTP.
  - **E-mail no desenvolvimento:** Mailpit (MIT) no compose, que recebe os e-mails e mostra numa página local. Muda a D-080, que deixava só o PostgreSQL no compose.
  - **Fatura:** um aviso 3 dias antes do fechamento, com o valor atual, e outro 3 dias antes do vencimento, que não sai se a fatura já foi paga.
- **Alternativas consideradas:** WebPush/web-push-csharp (MPL-2.0 e Portable.BouncyCastle de 2021); Web Push escrito à mão; System.Net.Mail (não recomendado pela Microsoft para código novo); e-mail só no log; avisar 1 dia antes; dias configuráveis.
- **Motivo:** bibliotecas MIT, mantidas e sem dependência abandonada. O Mailpit deixa testar o link de redefinição de verdade sem mandar e-mail.
- **Consequências** (decididas por recomendação):
  - Os avisos de sincronização e de autorização da Pluggy entram no catálogo e nas preferências agora, mas só disparam na etapa 9.
  - Os avisos dentro do app ficam numa lista aberta por um sino no topo da página, com o número de não lidos. Eles aparecem sempre, mesmo com o push e o e-mail desligados.
  - Um dispositivo é reconhecido por um cookie com um identificador aleatório, guardado no banco só como hash. Entrar sem esse cookie gera o aviso de login novo, com o navegador e o sistema, mas sem o IP.
  - Um job (D-038) gera os avisos de fatura quando o app inicia e a cada 6 horas. Cada aviso tem uma chave única, então sai uma vez só por fatura, e um servidor desligado de manhã ainda avisa à tarde.
  - O primeiro dispositivo da conta não gera aviso, porque é o de quem criou a conta.
  - O link de redefinição vale 1 hora e funciona uma vez só (o token muda junto com a senha).
  - As chaves VAPID são criadas com `make vapid`, que as guarda no user-secrets. Uma chave nova invalida as inscrições de push existentes.
  - Limitação: com SMTP lento, o login num dispositivo novo e o pedido de redefinição esperam o envio (até 10 segundos). E o tempo de resposta pode revelar se o e-mail existe. Para uma instância de uma pessoa só, o risco é baixo.
  - O "esqueci minha senha" só aparece com o SMTP configurado. A resposta é a mesma exista o e-mail ou não, e a redefinição não desliga o 2FA (D-055).
  - Sem as chaves VAPID, o canal de push fica indisponível na tela, como o de e-mail sem SMTP (D-070).

### D-110: Imagem Docker, migrations e backup
- **Data:** 2026-12-03
- **Status:** decidida (tags da imagem: decidida por recomendação)
- **Decisão:**
  - **Migrations:** o app aplica as migrations ao iniciar. Atualizar é só `docker compose pull && docker compose up -d` (fecha o ponto aberto na D-083).
  - **Imagem base:** `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra`, sem shell, rodando sem root. O "extra" traz o fuso de São Paulo (D-044) e o formato pt-BR.
  - **Backup (fecha a D-049):** `pg_dump` diário junto com as chaves do Data Protection, num arquivo cifrado com **age** no próprio servidor, guardado 14 dias numa pasta local e copiado com **rclone** para o Google Drive do autor.
  - **Tags:** cada merge na `main` publica `latest` e `sha-<commit>` no GHCR.
- **Alternativas consideradas:** migrations por comando separado; imagem Ubuntu completa ou Alpine; Backblaze B2 ou backup só no servidor; versões por tag do Git.
- **Motivo:** uma instância de uma pessoa só não precisa de um passo manual de migration, e o backup antes de atualizar cobre o risco. A imagem chiseled é menor e tem menos falhas de segurança. O Google Drive já existe (AI Pro) e só recebe um arquivo cifrado, fora da Oracle (D-084).
- **Consequências** (decididas por recomendação):
  - O health check do Docker chama o próprio app (`healthcheck`), porque a imagem não tem curl nem shell.
  - A imagem é compilada para amd64 e arm64 numa máquina só: o .NET e o Vite geram os arquivos de cada arquitetura sem emulação.
  - O CI só publica a imagem depois dos testes passarem, e nos PRs ele só compila a imagem, sem publicar.
  - O backup leva as chaves do Data Protection, sem as quais o segredo do 2FA e as sessões não abrem. A chave privada do age fica fora do servidor (gerenciador de senhas do autor).
  - Sem o rclone configurado, o backup fica só no servidor e o script avisa.
  - Atrás do proxy (Caddy ou Tailscale), o app lê os cabeçalhos `X-Forwarded-Proto` e `X-Forwarded-For` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`). Sem eles, o app acha que a conexão é HTTP, recusa os cookies seguros e conta todas as tentativas de login como um IP só. Isso é seguro porque a porta do app só aceita conexões do próprio servidor. Se ela for aberta para fora, qualquer um falsifica o IP e escapa do limite de tentativas.
  - O app não registra as checagens do `/health` no log, que senão ganharia uma linha a cada 30 segundos.

### D-111: Resultado da prova da Pluggy
- **Data:** 2026-12-21
- **Status:** decidida (o que muda decisões de produto fica para a etapa 9)
- **Decisão:** a prova da etapa 2 é um programa descartável em `probe/`, fora do Git, que lê 12 meses da conta real e grava dois arquivos na máquina do autor: o JSON completo, que só ele abre, e um relatório mascarado (campos, contagens, sinais, horários e listas conhecidas, sem descrição, nome, documento, valor ou id), que é o único que o Claude lê. Ela foi testada com respostas falsas da Pluggy (decidido por recomendação: as credenciais pessoais podem não alcançar o conector Sandbox).
- **Alternativas consideradas:** o Claude ler os dados completos; só o autor olhar e contar o que achou; escrever já o `PluggyClient` dentro da API.
- **Motivo:** responde o que a etapa 9 precisa sem mandar o extrato para fora da máquina, e não desenha o cliente antes de saber como os dados chegam.
- **Consequências** (confirmadas com a conta real em 2026-12-21):
  - **Acesso:** o Meu Pluggy agora é configurado no Passport (passport.pluggy.ai). Ele cria o Client ID e o Client Secret e mostra o `itemId` de cada conexão, sem Dashboard nem trial. Uma conexão nova só entra na API depois de marcada em "Conexões na API". O item aparece com o conector `MeuPluggy` (`isOpenFinance: false`).
  - **Client Secret:** vale 180 dias. É mais um prazo para o app avisar (etapa 9).
  - **Atualização:** o `nextAutoSyncAt` fica 24 horas depois do `lastUpdatedAt`. A sincronização a cada 6 horas (D-060) continua pegando a atualização cedo, mas os dados mudam uma vez por dia. O atraso real entre a transação e a chegada só pode ser medido nas sincronizações seguintes, porque na primeira importação tudo foi coletado no mesmo dia.
  - **Autorização:** o `consentExpiresAt` vem como `9999-12-31`, então a API não diz quando a autorização de cada banco vence. A D-062 precisa de outro jeito de avisar (por exemplo, a data informada pelo usuário mais a detecção de dados parados), decidido na etapa 9.
  - **`providerId`** vem sempre vazio, e o `transactionDateTime` também, nas contas. A reconciliação depois da renovação (D-061) é só por atributos: conta, data, valor, tipo e descrição.
  - **Datas:** nas contas, o `date` traz o horário real da transação (por exemplo, `01:19:18Z`, que em São Paulo ainda é o dia anterior). A hipótese da D-061 de ler só a parte da data erraria o dia dessas transações. A regra fica: converter para São Paulo (D-044), exceto os valores que são só data e vêm à meia-noite UTC, como o vencimento e o fechamento da fatura (`00:00:00Z`), dos quais se lê a data direto.
  - **Sinal:** na conta, DEBIT vem negativo e CREDIT positivo. No cartão é o contrário: a compra (DEBIT) vem positiva, o crédito negativo, e o saldo e o total da fatura vêm negativos. A importação usa o `type` para o sentido e o valor absoluto para a quantia, e grava com o sinal da D-103.
  - **Valores:** vêm em reais com centavos, não em centavos inteiros, e são lidos como `decimal`.
  - **Categorias:** todas as transações vêm com `category` (em inglês) e `categoryId`, o que confirma a D-064. Existe a categoria "Same person transfer".
  - **Transferências entre contas próprias:** todos os pares encontrados eram Pix no mesmo dia, e em todos pelo menos um lado tinha pagador e recebedor com o mesmo documento. A categoria sozinha não basta, porque parte dos pares veio como "Transfer - PIX". Houve pares ambíguos (o mesmo valor mais de uma vez no mesmo dia), então a confirmação do usuário (D-011) continua necessária. O sinal mais forte é: mesmo documento, valor oposto e a janela da D-066.
  - **Compras no débito** aparecem na conta corrente com `operationType` `OUTROS`.
  - O `paymentData` traz o CPF ou CNPJ, e às vezes o nome, de quem pagou e de quem recebeu. Se o app guarda esses dados de terceiros é decidido na etapa 9 (privacidade, D-090).
  - Nas contas, todas as transações vieram `POSTED`. As contas poupança aparecem mesmo zeradas.
  - **Cartão (resolvido na D-112):** o cartão de crédito principal não veio na conexão. Só apareceu um cartão com poucas transações, sem parcelas, sem pagamento de fatura (`PAGAMENTO_FATURA`) e com a lista `payments` da fatura vazia. As parcelas (D-009), o pagamento da fatura (D-008) e a soma da fatura ficam sem confirmação até essa conexão entrar.

### D-112: Compras no cartão: lançamento manual e importação da fatura
- **Data:** 2026-12-21
- **Status:** decidida (formato do arquivo: decidir quando a etapa começar; momento no roadmap: decidido por recomendação)
- **Decisão:** as compras no cartão de crédito entram de dois jeitos: o **lançamento manual** que já existe (painel rápido, texto rápido e parcelas, D-028 e D-107) e a **importação do arquivo da fatura**, que sai da v3 (D-004) e entra no MVP logo depois da sincronização da Pluggy (etapa 9).
- **Alternativas consideradas:** trazer de volta o atalho do iPhone (D-067), que era a recomendação; só o lançamento manual; decidir na etapa 9.
- **Motivo:** a prova (D-111) mostrou que o cartão usado no dia a dia, um cartão adicional de uma conta de outra pessoa, não vem pela Pluggy. O Meu Pluggy só lê dados do próprio titular, então conectar a conta do titular não é uma opção. O lançamento manual cobre o dia a dia, e a fatura confirma e completa o mês, com parcelas e compras online.
- **Consequências:**
  - A importação reaproveita a junção da D-068: o lançamento manual fica provisório até casar com a linha da fatura, e o que não tiver par entra como lançamento novo para revisão.
  - O formato do arquivo (PDF, OFX ou CSV) depende do que o banco oferece para o cartão adicional, e o autor confere antes da etapa começar. PDF é o mais trabalhoso de ler e o mais frágil quando o banco muda o layout.
  - A fatura só chega depois do fechamento, então no meio do mês o cartão mostra só o que foi lançado à mão.
  - A D-067 continua valendo: o atalho do iPhone fica fora do roadmap.

### D-113: Sincronização com a Pluggy
- **Data:** 2026-12-22
- **Status:** decidida (os itens marcados foram decididos por recomendação)
- **Decisão:**
  - **Conexões:** ficam numa tela em Configurações > Pluggy, onde o usuário cola cada `itemId` e vê o status, a última sincronização e os erros. O Client ID e o Client Secret continuam em variáveis de ambiente (D-054), nunca no banco nem no front.
  - **Contas:** na primeira sincronização, cada conta da Pluggy aparece para o usuário escolher: criar uma conta nova, ligar a uma conta existente ou ignorar.
  - **Vencimentos (substitui o mecanismo da D-062):** ao cadastrar uma conexão, o app guarda a data de vencimento da autorização (hoje mais 12 meses, editável). Para o Client Secret, guarda só a data de vencimento (hoje mais 180 dias, editável), nunca o segredo. Os dois avisam 30 e 7 dias antes. Além disso, o app avisa quando uma conexão passa de 48 horas sem atualizar ou dá erro.
  - **Dados de terceiros:** o app guarda, em cada transação, se quem pagou e quem recebeu têm o mesmo documento e o CPF ou CNPJ da outra parte. Os nomes e a resposta bruta da Pluggy são descartados.
  - **Histórico:** a primeira importação oferece 1, 3, 6 ou 12 meses, ou tudo o que a Pluggy tiver. O padrão é 12 meses.
  - **Revisão:** entra só o que precisa do usuário: transação sem categoria, transferência sugerida (D-011), junção ambígua (D-068) e lançamento manual sem par depois de 5 dias. A categoria vinda de uma regra ou da Pluggy entra direto.
  - **Regras (detalha a D-065):** as condições são: a descrição contém ou começa com um trecho, o documento da outra parte, a conta, entrada ou saída, e uma faixa de valor. A primeira regra da lista que bate vence, e a regra vence a categoria da Pluggy.
  - **Webhook:** entra já, com o endpoint, a verificação da assinatura e a fila, testado com chamadas falsas. A sincronização a cada 6 horas continua (D-060).
  - **Retentativas (D-061):** um `DelegatingHandler` próprio tenta de novo até 3 vezes em 429 e 5xx, respeitando o `Retry-After`. Nenhum pacote novo.
- **Alternativas consideradas:** itemIds em variável de ambiente; criar todas as contas sozinho; avisar só quando os dados param; guardar só o indicador de mesma pessoa, ou o JSON inteiro; revisar tudo o que chega; regras só com "contém" e documento, ou com expressões regulares; deixar o webhook para depois do deploy; o pacote Microsoft.Extensions.Http.Resilience.
- **Motivo:** renovar a autorização pode trocar o `itemId` todo ano, então ele precisa ser editável sem reiniciar o servidor. Escolher cada conta evita duplicar as contas manuais e deixa de fora as poupanças zeradas e o cartão antigo. A data guardada dá aviso antecipado, e a detecção de dados parados é a rede de segurança. O documento permite regras por pagador. A fila curta mantém o app automático.
- **Consequências:**
  - Na revisão, entram os itens pendentes de todos os meses importados, não só do mês atual (decidido por recomendação: como a categoria vem da Pluggy, a fila continua curta).
  - Todas as condições de uma regra precisam bater ao mesmo tempo. Para "isto ou aquilo", cria-se outra regra (decidido por recomendação).
  - O CPF ou CNPJ da outra parte é dado pessoal de terceiros: nunca aparece nos logs (D-090) e vai no backup cifrado (D-110).
  - A data de vencimento fica errada se o usuário renovar no banco sem atualizar no app. A tela de conexões mostra a data para ele conferir.
  - O webhook só funciona depois do deploy, com HTTPS, e se a Pluggy permitir registrá-lo com as credenciais do Passport, o que a documentação não diz.
  - A etapa sai em quatro PRs (decidido por recomendação): (a) cliente, conexões, contas e importação; (b) junção, transferências e revisão; (c) regras e mapeamento de categorias; (d) webhook e avisos de vencimento.

### D-114: Revisão, regras e histórico da sincronização
- **Data:** 2026-12-22
- **Status:** decidida (os itens marcados foram decididos por recomendação)
- **Decisão:**
  - **Fila de revisão:** calculada na hora, a cada pedido, a partir das transações. O banco guarda só o que o usuário dispensou: o par que não é transferência e o lançamento manual mantido sem par.
  - **Onde a revisão aparece:** um cartão "N itens para revisar" na tela Início (só quando há itens) e um item "Revisão" no menu lateral do desktop. A barra do celular não muda.
  - **Regras:** página própria (`/rules`), aberta por um botão em Configurações, com as regras ordenáveis e, abaixo, o mapeamento das categorias da Pluggy.
  - **Regra nova:** vale também para as transações que ainda estão sem categoria, nunca muda uma categoria já escolhida.
  - **Junção (decidido por recomendação):** a transação importada fica e o lançamento manual sai. A importada recebe a categoria do manual, ocupa o lugar dele numa transferência e é marcada como juntada, para não servir de par para outro manual. Parcelas não entram na junção.
  - **Regra nova no topo (decidido por recomendação):** uma regra criada entra em primeiro lugar, porque a regra criada a partir de uma correção precisa vencer a regra antiga que errou.
  - **Histórico (decidido por recomendação):** cada sincronização guarda início, fim, quantas transações entraram, quantas foram juntadas e o código do erro (D-088). A tela mostra as 20 últimas.
- **Alternativas consideradas:** guardar os itens da revisão numa tabela; revisão dentro de Lançamentos ou no lugar de Cartões na barra do celular; regras como seção de Configurações ou dentro de Categorias; regra só daqui para frente ou perguntando a cada vez; manter o lançamento manual e apagar o importado; regra nova no fim da lista.
- **Motivo:** a fila calculada nunca fica desatualizada quando o usuário edita ou apaga uma transação. Manter a importada deixa o `ExternalId` sempre numa linha vinda da Pluggy, o que simplifica a importação e a renovação.
- **Consequências:**
  - A consulta da revisão é mais pesada, o que não importa com um usuário por instância.
  - Uma categoria errada já escolhida não muda quando se cria uma regra; o usuário corrige essa transação à mão.


### D-115: Detalhes da revisão, do webhook e dos avisos da sincronização
- **Data:** 2026-12-21
- **Status:** decidida (os itens marcados foram decididos por recomendação)
- **Decisão:**
  - **Pagamento de fatura confirmado na revisão:** paga a fatura fechada mais antiga do cartão que ainda não está coberta pelos pagamentos, a mesma conta que a tela de cartões faz.
  - **Webhook (muda a D-060):** a assinatura HMAC da Pluggy é a única checagem; o `clientId` da mensagem não é mais conferido. Sem `Pluggy:WebhookSecret`, o endpoint não existe (404).
  - **Avisos:** com a autorização vencida, o app não manda "sem dados novos", só o aviso de autorização. O último dia da autorização ainda conta como válido; "venceu" sai no dia seguinte (decidido por recomendação).
  - **Categoria apagada:** as regras dela são apagadas e as categorias da Pluggy ligadas a ela voltam para "Mandar para a revisão". A confirmação de exclusão diz isso em texto fixo, sem a contagem (decidido por recomendação: a contagem pediria um campo novo na API).
  - **Junção automática conservadora (decidido por recomendação):** a importação só junta quando há exatamente um lançamento manual candidato e ele não serve também para outra transação importada ainda não juntada. O resto vai para a revisão.
  - **Fila do webhook (decidido por recomendação):** em memória, com até 100 itens; avisos do mesmo item que chegam em 5 segundos viram uma sincronização só; fila cheia responde 503 para a Pluggy tentar de novo. O que se perder num reinício é coberto pela sincronização a cada 6 horas.
  - **Telas (decidido por recomendação):** a categoria na revisão é salva por botão, não ao trocar o seletor (WCAG 3.2.2); "Sempre usar…" aparece depois de salvar uma troca de categoria, com o trecho da descrição editável; valor mínimo ou máximo zero numa regra quer dizer "sem limite".
- **Alternativas consideradas:** o usuário escolher a fatura, ou nenhuma; manter o `clientId` ou criar `Pluggy:WebhookClientId`; mandar os dois avisos; bloquear a exclusão da categoria; fila do webhook no banco.
- **Motivo:** a fatura mais antiga acerta o caso comum sem tela nova e para os lembretes de vencimento. O segredo da assinatura é de uma aplicação só, e a Pluggy diz que ela é a prova de verdade; conferir o `clientId` só derrubaria os avisos se o webhook ficasse numa aplicação diferente da do Passport.
- **Consequências:**
  - Pagar faturas fora de ordem marca a fatura errada; o usuário corrige na tela de cartões.
  - Na troca do segredo do webhook, os avisos falham com 401 por alguns minutos; a sincronização a cada 6 horas cobre.
  - O cartão de crédito principal não vem pela Pluggy (D-112), então a regra da fatura vale para cartões que vierem.

### D-116: Importação da fatura do cartão em PDF
- **Data:** 2026-12-21
- **Status:** decidida (os itens marcados foram decididos por recomendação)
- **Decisão:**
  - **Formato:** PDF, o que o Bradesco oferece para o cartão adicional (detalha a D-112).
  - **Biblioteca:** PdfPig 0.1.16 (Apache-2.0), que lê o texto com a posição de cada palavra e abre PDF com senha.
  - **Layout sem dados reais:** uma prova em `probe/` (fora do Git, como na etapa 2) lê o PDF e grava um relatório mascarado: dígitos viram 9 e toda palavra fora de uma lista de rótulos comuns de fatura vira X. O Claude lê só o relatório.
  - **Senha do PDF:** pedida a cada importação, usada só em memória, nunca gravada nem levada aos logs.
  - **Fluxo:** na fatura do cartão, "Importar PDF" mostra uma prévia (linhas lidas, quais casam com os lançamentos manuais, quais são novas e a soma) e só grava ao confirmar. O PDF nunca é guardado.
  - **Layout (visto na prova, com um PDF do site do Bradesco):** a tabela tem Data, Lançamentos, Valor (US$), Cotação (US$) e Valor (R$). O dia aparece acima da linha e o mês abreviado ("DEZ") abaixo, só na primeira compra do dia; a parcela vem no fim da descrição, como "( 02/10 )"; as datas não têm ano, que sai da data de vencimento. O PDF exportado pelo app do celular é só imagem e não serve.
  - **Parcelas:** uma linha "( k/n )" casa com a parcela k de uma compra parcelada já lançada com o mesmo valor; sem ela, entra só a parcela do mês, como lançamento comum.
  - **Créditos:** um valor com menos antes ("-45,90") é estorno ou crédito e entra positivo.
  - **Total:** o total não está no texto do PDF (fica numa imagem), então a prévia mostra a soma das linhas para o usuário comparar com o impresso.
  - **Confirmar:** o front reenvia as linhas da prévia, e o servidor refaz a junção antes de gravar; nada fica guardado entre os dois passos, e o PDF e a senha trafegam uma vez só.
  - **Linha importada (decidido por recomendação):** cada linha vira uma transação importada da conta do cartão, com um id calculado da data, do valor, da descrição e da posição entre linhas iguais. Importar o mesmo PDF de novo não duplica nada, e a junção, as regras e a revisão da etapa 9 valem para ela.
- **Alternativas consideradas:** iText e PDFsharp (AGPL, não combinam com a licença MIT, D-092); Docnet.Core (parada desde 2023); o autor descrever o layout ou montar um PDF falso; guardar a senha cifrada ou tirar a senha antes; gravar direto e mandar o resto para a revisão.
- **Motivo:** a PdfPig é a única opção permissiva e mantida que dá as posições, de que um leitor de colunas precisa. A prévia mostra um erro de leitura antes de ele entrar no banco, e a senha pedida a cada vez evita guardar um dado ligado ao CPF.
- **Consequências:**
  - A PdfPig ainda está na versão 0.x: uma atualização pode mudar a API.
  - O leitor depende do layout do Bradesco; se o banco mudar o PDF, a importação falha com um erro claro, e os testes usam um PDF montado com o mesmo layout.
  - Uma senha errada responde com um código de erro próprio, sem dizer nada do conteúdo.

