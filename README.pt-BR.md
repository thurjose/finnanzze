# Finnanzze

[English](README.md)

Um app de finanças pessoais para hospedar você mesmo: entradas e saídas com categorias, cartões de crédito
com faturas e parcelas, resumo do mês e avisos de faturas e de logins. Cada instância é de uma pessoa só,
que roda o app no próprio servidor.

O objetivo é parar de lançar gastos na mão. As transações do banco (Pix e débitos) vão chegar pelo Open
Finance, com o [Meu Pluggy](https://docs.pluggy.ai/en/docs/guides/meu-pluggy-personal-use.md), que é
gratuito para uso pessoal. Essa sincronização é o próximo passo grande e **ainda não existe**: hoje todo
lançamento é feito no app.

Também é um projeto de portfólio, feito para ser explicado parte por parte numa entrevista técnica.

## O que já funciona

- Contas, categorias com ícone, lançamentos, transferências entre contas e um painel rápido que entende
  textos curtos como "ifood 48,90".
- Cartões de crédito com limite, dia de fechamento e de vencimento, faturas com situação, pagamento
  parcial ou total e compras parceladas com o progresso das parcelas.
- Tela inicial com o saldo do mês, os gastos por categoria, as próximas faturas e os últimos lançamentos.
- Avisos no app, por notificação (Web Push) e por e-mail: fatura perto de fechar ou de vencer e login num
  dispositivo novo. Cada aviso e cada canal podem ser desligados.
- Login com verificação em duas etapas opcional (TOTP), códigos de recuperação, "esqueci minha senha" por
  e-mail e um comando no servidor como último recurso.
- Instalável no celular (PWA), em português e inglês, com tema claro e escuro e sete cores.

## Arquitetura

```mermaid
flowchart LR
    browser["Navegador ou app instalado<br/>React + TypeScript (PWA)"]
    proxy["Proxy com HTTPS<br/>Caddy ou Tailscale"]
    subgraph server["Servidor (Docker Compose)"]
        api["API ASP.NET Core<br/>também serve o front"]
        job["Job em segundo plano<br/>lembretes de fatura"]
        db[("PostgreSQL")]
    end
    smtp["Servidor SMTP"]
    push["Serviços de push<br/>dos navegadores"]
    pluggy["Meu Pluggy<br/>(planejado)"]

    browser --> proxy --> api
    api --> db
    job --> db
    api --> smtp
    api --> push
    api -.-> pluggy
```

- **Back-end:** .NET 10 (LTS) com controllers. As regras de negócio ficam no `Finnanzze.Domain`, que não
  depende de mais nada e é feito com testes primeiro. O `Finnanzze.Api` tem uma pasta por funcionalidade,
  EF Core com PostgreSQL, ASP.NET Core Identity com cookies, FluentValidation e ProblemDetails com códigos
  de erro.
- **Front-end:** React 19, TypeScript, Vite, Tailwind com shadcn/ui, TanStack Query, react-i18next e
  Recharts. Os tipos da API são gerados a partir do documento OpenAPI dela.
- **Testes:** xUnit v3 e AwesomeAssertions. Os testes da API rodam num PostgreSQL de verdade, criado pelo
  Testcontainers. Um teste falha se dados financeiros ou credenciais chegarem aos logs. Vitest e Testing
  Library no front.
- **Entrega:** cada merge na `main` publica uma imagem Docker para amd64 e arm64 no GitHub Container
  Registry.

Cada escolha, com as alternativas e os motivos, está em [docs/decisoes.md](docs/decisoes.md).

## Rodar na sua máquina

Você precisa do Docker, do SDK do .NET definido no [global.json](global.json) e da versão do Node que
está no [.nvmrc](.nvmrc).

```bash
make setup   # instala as dependências
make dev     # banco, API na porta 5080 e front em http://localhost:5173
make demo    # num banco vazio: uma conta com dados fictícios (mostra a senha)
```

O `make help` lista o resto, como `make test` e `make check`, que roda as mesmas verificações do CI. Os
e-mails do servidor de desenvolvimento abrem em http://localhost:8025 (Mailpit).

## Hospedar a sua instância

A pasta [deploy](deploy) tem o que vai para o servidor.

1. Num servidor Linux com Docker, copie `deploy/compose.yaml`, `deploy/backup.sh`, `deploy/restore.sh` e
   `deploy/.env.example` para uma pasta como `/opt/finnanzze`, e renomeie o `.env.example` para `.env`.
2. Preencha o `.env`. Só o `POSTGRES_PASSWORD` é obrigatório. E-mail, push e backup são opcionais, e o
   arquivo explica cada valor.
3. Suba com `docker compose up -d`. O app cria as tabelas e escuta em `127.0.0.1:8080`.
4. Coloque na frente um proxy com HTTPS que envie `X-Forwarded-Proto` e `X-Forwarded-For`. Com o Caddy no
   servidor, basta um `Caddyfile` com `finnanzze.exemplo.com.br { reverse_proxy 127.0.0.1:8080 }`. O app
   não funciona sem HTTPS, porque os cookies dele só trafegam por HTTPS.
5. Abra o endereço e crie a conta com o código de configuração do `docker compose logs app` (ou o que
   estiver em `Setup__Code`). Depois disso, o cadastro fecha.

Para atualizar: faça um backup e rode `docker compose pull && docker compose up -d`. O app aplica as
mudanças no banco quando inicia.

Se você perder o acesso à conta, `docker compose exec app dotnet Finnanzze.Api.dll reset-access` cria uma
senha nova e desliga a verificação em duas etapas.

### Backup

O `backup.sh` salva o banco e as chaves de criptografia do app num arquivo só, cifrado com o
[age](https://age-encryption.org), guarda 14 dias deles em `backups/` e, se configurado, copia com o
[rclone](https://rclone.org) para outro lugar, como o Google Drive. Sem as chaves, as sessões caem e o
segredo da verificação em duas etapas não pode ser lido, por isso elas vão no mesmo arquivo.

1. Instale o `age` e o `rclone` no servidor.
2. Crie o par de chaves no seu próprio computador com `age-keygen -o finnanzze-backup.key`. Coloque a chave
   pública (`age1...`) em `BACKUP_AGE_RECIPIENT` e guarde o arquivo no seu gerenciador de senhas, **não no
   servidor**.
3. Opcional: configure um destino com `rclone config` e coloque o nome dele em `BACKUP_RCLONE_REMOTE`, como
   `gdrive:finnanzze`.
4. Agende no cron: `30 3 * * * /opt/finnanzze/backup.sh >> /opt/finnanzze/backups/backup.log 2>&1`

Para voltar um backup, `./restore.sh backups/<arquivo>.tar.age <arquivo da chave privada>` troca todos os
dados da instância pelos dados do arquivo.

## O que sai do seu servidor

Cada instância guarda os dados de uma pessoa, a dona dela. Alguns dados vão para outros serviços:

- **E-mail (SMTP):** os avisos que você deixar ligados por e-mail levam o texto deles, como o nome de um
  cartão e o valor de uma fatura. O provedor que você configurar e a sua caixa de entrada veem esse texto.
- **Notificações push:** o conteúdo vai cifrado para o seu dispositivo. O serviço de push do navegador
  (Apple, Google ou Mozilla) só vê quando uma mensagem vai para qual dispositivo.
- **Meu Pluggy (planejado):** vai ler as transações do seu banco, com a sua autorização, e mandar para a
  sua instância.
- **Google Gemini (planejado para uma versão futura):** só as transações enviadas à IA para sugerir
  categorias.

## Como a IA foi usada

Este projeto foi feito com o [Claude Code](https://claude.com/claude-code). O Arthur definiu os objetivos
e tomou as decisões de produto, arquitetura, bibliotecas e aparência numa entrevista estruturada,
registrada em [docs/decisoes.md](docs/decisoes.md). O Claude escreveu o código, explicou cada parte e
propôs opções com os prós e contras. O Arthur revisou e aprovou cada etapa, que chegou à `main` por um
pull request com o CI verde. Os commits escritos com IA têm a linha `Co-Authored-By`.

## Licença

[MIT](LICENSE)
