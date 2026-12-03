# Finnanzze

[Português](README.pt-BR.md)

A self-hosted personal finance app: income and expenses with categories, credit cards with bills and
installments, a month summary and notices about bills and sign-ins. Each instance belongs to one person,
who runs it on their own server.

The goal is to stop typing expenses by hand. Bank transactions (Pix and debits) will arrive through Open
Finance with [Meu Pluggy](https://docs.pluggy.ai/en/docs/guides/meu-pluggy-personal-use.md), which is free
for personal use. That sync is the next big step and **is not built yet**: today every transaction is
typed in the app.

It is also a portfolio project, built to be explained piece by piece in a technical interview.

## What works today

- Accounts, categories with icons, transactions, transfers between accounts, and a quick panel that
  understands short texts such as "ifood 48,90".
- Credit cards with limit, closing and due days, bills with their status, partial or full payments, and
  installment purchases with their progress.
- A home screen with the balance of the month, spending per category, the next bills and the latest
  transactions.
- Notices in the app, by Web Push and by email: bills about to close or fall due, and sign-ins on a new
  device. Each notice and channel can be turned off.
- Sign-in with optional two-step verification (TOTP), recovery codes, "forgot my password" by email and a
  server command for the last resort.
- Installable on the phone (PWA), in Portuguese and English, with a light and a dark theme and seven
  colors.

## Architecture

```mermaid
flowchart LR
    browser["Browser or installed app<br/>React + TypeScript (PWA)"]
    proxy["HTTPS proxy<br/>Caddy or Tailscale"]
    subgraph server["Server (Docker Compose)"]
        api["ASP.NET Core API<br/>also serves the front-end"]
        job["Background job<br/>bill reminders"]
        db[("PostgreSQL")]
    end
    smtp["SMTP server"]
    push["Push services<br/>of the browsers"]
    pluggy["Meu Pluggy<br/>(planned)"]

    browser --> proxy --> api
    api --> db
    job --> db
    api --> smtp
    api --> push
    api -.-> pluggy
```

- **Back-end:** .NET 10 (LTS) with controllers. The business rules live in `Finnanzze.Domain`, which
  depends on nothing else and is built test first. `Finnanzze.Api` has one folder per feature, EF Core
  with PostgreSQL, ASP.NET Core Identity with cookies, FluentValidation and ProblemDetails with error
  codes.
- **Front-end:** React 19, TypeScript, Vite, Tailwind with shadcn/ui, TanStack Query, react-i18next and
  Recharts. The API types are generated from its OpenAPI document.
- **Tests:** xUnit v3 and AwesomeAssertions. The API tests run against a real PostgreSQL started by
  Testcontainers. One test fails if financial data or credentials reach the logs. Vitest and Testing
  Library for the front-end.
- **Delivery:** every merge into `main` publishes a Docker image for amd64 and arm64 to the GitHub
  Container Registry.

Each choice, with the alternatives and the reasons, is in [docs/decisoes.md](docs/decisoes.md)
(in Portuguese).

## Run it on your machine

You need Docker, the .NET SDK set in [global.json](global.json) and the Node version in [.nvmrc](.nvmrc).

```bash
make setup   # install the dependencies
make dev     # database, API on :5080 and front-end on http://localhost:5173
make demo    # in an empty database: an account with invented data (shows the password)
```

`make help` lists everything else, such as `make test` and `make check`, which runs the same checks as
the CI. The emails of the development server open at http://localhost:8025 (Mailpit).

## Host your own instance

The [deploy](deploy) folder has what goes to the server.

1. On a Linux server with Docker, copy `deploy/compose.yaml`, `deploy/backup.sh`, `deploy/restore.sh` and
   `deploy/.env.example` to a folder such as `/opt/finnanzze`, and rename `.env.example` to `.env`.
2. Fill in `.env`. Only `POSTGRES_PASSWORD` is required. Email, push and backup are optional, and the file
   explains each value.
3. Start it with `docker compose up -d`. The app creates the tables and listens on `127.0.0.1:8080`.
4. Put an HTTPS proxy in front of it that sends `X-Forwarded-Proto` and `X-Forwarded-For`. With Caddy on
   the server, a `Caddyfile` with `finnanzze.example.com { reverse_proxy 127.0.0.1:8080 }` is enough. The
   app does not work without HTTPS, because its cookies only travel over it.
5. Open the address and create the account with the setup code from `docker compose logs app` (or the one
   in `Setup__Code`). After that, sign-up closes.

To update: make a backup, then run `docker compose pull && docker compose up -d`. The app applies the
database changes when it starts.

If you lose access to the account, `docker compose exec app dotnet Finnanzze.Api.dll reset-access` creates
a new password and turns the two-step verification off.

### Backup

`backup.sh` saves the database and the encryption keys of the app in one file encrypted with
[age](https://age-encryption.org), keeps 14 days of them in `backups/` and, if configured, copies them
with [rclone](https://rclone.org) to another place, such as Google Drive. Without the keys, the sessions
end and the two-step verification secret cannot be read, so they go in the same file.

1. Install `age` and `rclone` on the server.
2. Create the key pair on your own computer with `age-keygen -o finnanzze-backup.key`. Put the public key
   (`age1...`) in `BACKUP_AGE_RECIPIENT` and keep the file in your password manager, **not on the server**.
3. Optional: set up a remote with `rclone config` and put its name in `BACKUP_RCLONE_REMOTE`, such as
   `gdrive:finnanzze`.
4. Schedule it with cron: `30 3 * * * /opt/finnanzze/backup.sh >> /opt/finnanzze/backups/backup.log 2>&1`

To bring a backup back, `./restore.sh backups/<file>.tar.age <private key file>` replaces every data of
the instance with the data of the file.

## What leaves your server

Each instance keeps the data of one person, its owner. Some data goes to other services:

- **Email (SMTP):** the notices you leave on by email carry their text, such as the name of a card and
  the amount of a bill. The provider you configure and your mailbox see them.
- **Push notifications:** the content is encrypted for your device. The push service of the browser
  (Apple, Google or Mozilla) only sees when a message goes to which device.
- **Meu Pluggy (planned):** it will read your bank transactions, with your authorization, and send them to
  your instance.
- **Google Gemini (planned for a later version):** only the transactions sent to the AI for categories.

## How AI was used

This project was built with [Claude Code](https://claude.com/claude-code). Arthur set the goals and made
the decisions about product, architecture, libraries and appearance in a structured interview, recorded
in [docs/decisoes.md](docs/decisoes.md). Claude wrote the code, explained it part by part and proposed
options with their trade-offs. Arthur reviewed and approved each step, which reached `main` through a pull
request with the CI green. Commits written with AI carry a `Co-Authored-By` line.

## License

[MIT](LICENSE)
