# Cyber Cougars Club Order & Event System (CCOS)

[![Codacy Badge](https://app.codacy.com/project/badge/Grade/2475183df0864c119ed10ff384c69e47)](https://app.codacy.com/gh/MavScriptBlu/TeamCaret/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_grade)

**Live site:** <https://ccos-web-caret26.azurewebsites.net/>

CCOS is the online store and event system for the Cyber Cougars club. Members and guests buy club
merch and event tickets in one cart. Officers run the club from the same site: they add products and
events, manage venues, and track every order from placed to picked up.

Built by **Team Caret** for Software Architecture over seven sprints, using Scrum with Jira.

## What it does

**For members and guests**

- Browse merch with photos, sizes and member prices, and see upcoming events with their venues.
- Put merch and paid event tickets in one cart, change quantities, and check out.
- RSVP to free events with one click, and cancel an RSVP.
- See past orders and upcoming events under **My orders**.

**For officers**

- Add, edit, remove and restore products, events and venues, and upload product photos.
- See every order, filter by status, and mark it paid, picked up or canceled (with a confirm step).
- See **Who's coming** to each event.
- Every removal and status change records which officer did it and when.

## Screenshots

| Merch | Events |
| ----- | ------ |
| ![Merch page with product cards](docs/screenshots/merch.png) | ![Events page with upcoming events](docs/screenshots/events.png) |
| **Cart and checkout** | **Officer orders** |
| ![Cart with merch and an event ticket](docs/screenshots/cart.png) | ![Officer Orders page with status filters](docs/screenshots/officer-orders.png) |

## How it's built

```text
Browser
  -> CCOS.Web        Razor Pages website (what people see; keeps the cart in the session)
  -> CCOS.Api        ASP.NET Core Web API (sign-in tokens, officer-only routes)
  -> Repositories    the queries and business rules (stock, seat limits, order status)
  -> CCOS.Data       Entity Framework Core models and migrations
  -> PostgreSQL      Azure Database for PostgreSQL in production, a Docker container locally
```

- **.NET 10** for every project. The website never touches the database. It only calls the API,
  and both sides share request and response types from `shared/CCOS.Shared`.
- **ASP.NET Core Identity** for accounts, with officer and member roles. The API only takes bearer tokens.
- **Azure App Service** hosts the website and the API (setup in `docs/DEPLOYMENT_AZURE.md`).
- **Testing:** 500+ xUnit tests across the API, the data layer and the website. Some run against
  real PostgreSQL to catch race conditions, like two people buying the last ticket.
- **GitHub Actions** builds, checks formatting, runs every test, and starts the whole app in
  containers on every pull request. **Codacy** checks code quality, and **Dependabot** opens
  package updates weekly.

## Run it locally

You need Docker (or Podman) and the .NET 10 SDK.

```bash
cp .env.example .env    # the shared dev settings work as they are
task up                 # builds and starts the database, API and website
task migrate            # first time only: creates the tables
```

Then open <http://localhost:8080>. No [Task](https://taskfile.dev)? `docker compose up -d --build`
does the same as `task up`. Full details are below.

## Team

| Name | Role |
| ---- | ---- |
| Dylan Morzfeld | Product Owner, full stack |
| Blu Johnas | DevOps and database (Azure, deployment, data) |
| Seng Lee | Frontend and officer tools |

## Project docs

- Proposal: `docs/Project Proposal_ Cyber Cougars Club Order & Event System (CCOS).md`
- Database design: `docs/backend/` (ERD and schema)
- Feature designs from Jira: `docs/Jira-Archive/`
- Design decisions by date: `docs/CHANGELOG.md`
- Team rules and coding standards: `docs/TEAM_RULES.md`, `docs/CODING_STANDARDS.md`

---

## For developers

Everything below is for working on the code.

## Local Database Setup

1. Copy `.env.example` and rename the copy to `.env`. The shared dev settings in it work
   as they are, so you don't have to type anything. `.env` is gitignored, so never commit it.
2. Start Docker Desktop, then from the repo root run:

   ```bash
   docker compose up -d ccos-db
   ```

   Using Podman instead? Run `podman machine start`, then `podman compose up -d ccos-db`.
   Same file, same result. Details in `docs/database-setup.md`.

   Shortcut: if you have [Task](https://taskfile.dev) installed, run `task db` to start
   just the database, or `task up` for the whole app (see below). `task down` stops it all.
   Run `task` to see every shortcut.

3. Put the connection string in your user secrets and create the tables with `task migrate`.
   Then `dotnet run` the API and it uses PostgreSQL. Exact commands are in `backend/README.md`.
4. Want to look at the tables? Connect DBeaver to `localhost:5432`, user `ccos-db`,
   and the password from your `.env`.

Full steps and troubleshooting are in `docs/database-setup.md`.

## Run the Whole App in Containers

With your `.env` set up (step 1 above) and Docker or Podman running:

```bash
task up      # builds and starts the database, API, and website
task down    # stops everything (database data stays)
task logs    # watch all three (Ctrl+C to quit)
```

No Task? `docker compose up -d --build` does the same thing.

### Ports: what's where

| Piece    | Container  | Open it on your computer                  | Port inside Docker | Change it with  |
| -------- | ---------- | ----------------------------------------- | ------------------ | --------------- |
| Website  | `ccos-web` | `http://localhost:8080`                   | 8080               | `WEB_PORT`      |
| API      | `ccos-api` | `http://localhost:8081/api/products`      | 8080               | `API_PORT`      |
| Database | `ccos-db`  | `localhost:5432` (DBeaver, `dotnet ef`)   | 5432               | `POSTGRES_PORT` |

- Set the "Change it with" names in your `.env` only if something else already uses the port.
- Containers talk to each other by name, not `localhost`. The website reaches the API at `http://ccos-api:8080/`.
- Running the API yourself with `dotnet run`? It listens on `http://localhost:5173` instead.

The first `task up` takes a few minutes because it downloads .NET. After that it's quick.
Each project has its own `Dockerfile` (`backend/CCOS.Api/Dockerfile`, `frontend/CCOS.Web/Dockerfile`),
and `.dockerignore` keeps your `.env` and build junk out of the images.

All three containers work together: the website calls the API container, and the API container
uses the PostgreSQL container (same user, password and database as your `.env`). The tables are not
there on a brand new database, so run `task migrate` once after your first `task up` (see
`backend/README.md`). Port taken? Set `WEB_PORT`, `API_PORT` or `POSTGRES_PORT` in your `.env`.

## Build, Test, and CI

With [Task](https://taskfile.dev) installed:

```bash
task build   # dotnet build CCOS.slnx
task test    # dotnet test CCOS.slnx
task format  # fixes spacing and indents to match .editorconfig
task lint    # checks formatting without changing anything (CI runs this)
```

Every task prints a "starting" line and a "Done." line, so you can tell it finished. If something
fails, the red error from Task or dotnet shows up instead of "Done.".

**Code style:** `.editorconfig` holds the team's style rules, and Visual Studio, VS Code and
Rider read it automatically. `Directory.Build.props` turns on Microsoft's built-in code checks
(analyzers) for every project. They show up as warnings when you build, never errors.
If CI says your formatting is off, run `task format` and commit what it changed.

**Code comments:** every class and public method has a `///` summary that says what it is for,
and tricky steps have a short `//` note above them. Blank lines split the code into logical blocks.
Names are spelled out in full (`item`, not `i`). Keep this up when you add code
(details in `docs/CODING_STANDARDS.md`).

**Testing:** xUnit for tests. The frontend is Razor Pages (`.cshtml`), so page tests use
`Microsoft.AspNetCore.Mvc.Testing`, which runs the site in memory and lets a test load a page.

GitHub Actions (`.github/workflows/ci.yml`) runs on every push and pull request. It runs
`task build`, `task lint` and `task test`, and it also runs `task up`, waits for PostgreSQL, applies
every migration with `dotnet ef database update`, checks that the API and website answer, then stops
them with `task down`. If the CI check goes red on a PR, click it to see which step failed.

Dependabot (`.github/dependabot.yml`) opens a PR once a week when a NuGet package or
GitHub Action has an update. CI runs on it, so merge it if it's green.

## Project Structure

```structure
TeamCaret/
├── backend/              ASP.NET Core Web API + EF Core (Web API, repository, data layers)
├── frontend/             Razor Pages app that calls the backend API (view layer)
├── shared/               DTOs/enums shared between backend and frontend (the API contract)
├── docs/                 Proposal, ERD, schema, backlog, changelog
│
├── .github/
│   ├── workflows/
│   │   └── ci.yml        GitHub Actions: build, lint, test, and app start check
│   └── dependabot.yml    Weekly update PRs for NuGet packages and Actions
│
├── .config/
│   └── dotnet-tools.json Pins the `dotnet ef` tool version (`dotnet tool restore` installs it)
│
├── docker-compose.yml    Local PostgreSQL, API, and website containers (reads .env)
├── Taskfile.yml          Shortcuts: `task up`, `task down`, `task build`, `task test`, `task lint`
├── Directory.Build.props Turns on .NET code checks for every project
├── .editorconfig         Code style rules (spacing, naming) every editor reads
├── .dockerignore         Keeps .env and build output out of Docker images
├── .env.example          Template for your local .env (copy it, add your password)
├── .gitignore
└── README.md
```

Each of `backend/`, `frontend/`, and `shared/` has its own README describing
what goes in it.
