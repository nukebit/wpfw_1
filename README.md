# Brian Arjun portfolio

A React portfolio built with Vite and React Router, connected to the existing
ASP.NET Core Identity API and SQL Server database. The code and comments are in
English. The React structure follows the MovieLab examples from lessons 9 and 10.

## Opdracht 6: lokaal starten met Docker Compose

Start Docker Desktop met Linux-containers. Kopieer `.env.example` in de root naar
`.env` en vul een uniek SQL Server-wachtwoord in. Gebruik minimaal twaalf tekens
met hoofdletters, kleine letters, cijfers en een speciaal teken. Zet de waarde
tussen enkele aanhalingstekens als ze een `$` of `#` bevat.

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
# Zorg dat MSSQL_SA_PASSWORD in .env is ingevuld.
docker compose up --build -d
docker compose ps
```

Open [het portfolio](http://127.0.0.1:8080). Nginx serveert de React-productiebuild
en stuurt `/api` door naar de API-container. SQL Server is bereikbaar voor de API
op het Compose-netwerk. Na de SQL-healthcheck past de API de EF Core-migraties toe
en vult hij lege tabellen met voorbeelddata. Als de site eerder opent dan de API,
wacht dan tot de API is gestart en ververs.

Registreer testaccounts via de website. Laat één account Gast en geef de andere
accounts via het beheercommando de gewenste rol. Log daarna opnieuw in.

```powershell
docker compose exec api dotnet PortfolioApi.dll --assign-role editor@example.test Editor
docker compose exec api dotnet PortfolioApi.dll --assign-role admin@example.test Admin
```

Maak als Editor een herkenbaar project of een herkenbare blogpost. Noteer de
titel en bewaar de detail-URL. Gebruik de volgende opdrachten om de drie
containers te vervangen en het benoemde databasevolume te behouden.

```powershell
docker compose ps -q
docker compose down
docker compose up -d
docker compose ps -q
```

Open dezelfde detail-URL opnieuw. De container-ID's zijn veranderd en de titel
en inhoud horen gelijk te blijven. Bewaar screenshots van `docker compose ps`
en het item vóór en na vervanging. Laat `--volumes` weg bij `docker compose down`.
De GitHub-workflow voert dezelfde gegevenscontrole ook uit met een tijdelijke
Compose-stack en een apart testaccount.

Volg [Azure-inrichting, publicatie en demobewijs](docs/AZURE_STAPPEN.md) voor de
twee publicaties via GitHub Actions en de controles op de live website.

## Requirements and local startup without the full Docker stack

Install Node.js 22.12 or newer (Node 22.20 is suitable), the .NET 10 SDK and
SQL Server Database Engine. Keep SQL Server (MSSQLSERVER) running.

### 1. Database and API

The default connection in `backend/appsettings.json` uses Windows authentication:

```text
Server=localhost;Database=WpfwPortfolioDb;Trusted_Connection=True;TrustServerCertificate=True;
```

Use the ignored `backend/appsettings.Local.json` or the
`ConnectionStrings__PortfolioDatabase` environment variable for machine-specific
settings. Never commit passwords or production connection strings.

From the repository root:

```powershell
dotnet restore Portfolio.slnx
dotnet run --project backend
```

The Development profile applies EF Core migrations and seeds empty tables.
The API runs at http://localhost:5074.
Open [Swagger](http://localhost:5074/swagger/index.html).

For a database that predates EF migrations, follow the checks in
`backend/Data/BaselineExistingDatabase.sql` before applying migrations.
Do not drop an existing database to work around a connection error.

SQL Server can also run through `backend/compose.yaml`. Supply your own strong
`MSSQL_SA_PASSWORD` in the ignored `backend/.env`, run
`docker compose -f backend/compose.yaml up -d`, and configure the corresponding
SQL login connection locally. The Docker database is separate from an existing
Windows SQL Server database. Use a free host port if port 1433 is already in use.

### 2. React

In a second terminal:

```powershell
cd frontend
npm install
npm run dev
```

Open [the portfolio](http://127.0.0.1:5173). Vite forwards `/api` to
`http://localhost:5074`. React uses relative API URLs with
`credentials: "include"`; the browser stores the Identity cookie for the
frontend origin. Use the same hostname throughout the demo. For writes, the
client requests a token from `/api/auth/csrf` and sends it in `X-CSRF-Token`.

All portfolio lists and details come from the API and SQL Server. There is no
local JSON fallback. The home page preserves the original Open-Meteo weather
feature and the contact demonstration form.

### 3. Accounts and test roles

Register three accounts through React: one guest, one editor and one admin.
Registration always assigns `Gast`; users cannot request an elevated role.
Sign in with the guest to verify the read-only interface.

Stop the API before using the existing local role assignment command:

```powershell
dotnet run --project backend -- --assign-role editor@example.test Editor
dotnet run --project backend -- --assign-role admin@example.test Admin
```

Replace the example emails with accounts you registered. Start the API again,
then sign out and sign in again to refresh the roles in the cookie.

| User | Lists and details | POST, PUT and DELETE |
| --- | --- | --- |
| Visitor | Public | 401 |
| Gast | Public | 403 |
| Editor | Public | Allowed |
| Admin | Public | Allowed |

`GET /api/auth/me` returns `id`, `email` and `roles`. It returns 401 without a
valid session. React calls it after login and on every page reload.
`POST /api/auth/logout` removes the session cookie. Write access remains
protected by the API's `CanEditPortfolio` policy.

## Routes and code structure

| Browser route | Purpose |
| --- | --- |
| `/` | About, live weather and contact demonstration |
| `/projects` | Project list and Editor/Admin management |
| `/projects/:id` | Project detail |
| `/blogposts` | Blog list and Editor/Admin management |
| `/blogposts/:id` | Blog detail |
| `/register` | Register a Gast |
| `/login` | Cookie-based sign in |
| Any other route | Page not found |

- `src/api/client.js`: fetch, cookies, empty responses and readable HTTP errors.
- `src/api/projects.js`, `blogposts.js`, `auth.js`: endpoint-specific functions.
- `src/auth/AuthContext.jsx`: session state, reload lookup and `canEdit`.
- `src/hooks/useApiResource.js`: loading, empty, error and missing item states.
  Effect cleanup aborts old requests; the resource key also prevents a stale
  detail from appearing during an ID change.
- `src/components/ResourceManager.jsx`: the lesson's list/form/save/delete flow,
  shared by the project and blog overview.
- `ProjectForm` and `BlogPostForm`: controlled fields, DTO length limits,
  whitespace validation, server errors, labels and busy states.
- `ProjectCard` and `BlogPostCard`: props and links to details.

GET flow: page → API function → fetch client → controller → service →
repository → EF Core → SQL Server → JSON → React state → cards.

Write flow: form → save callback → POST/PUT/DELETE → Identity cookie
authentication → role policy → DTO validation → service/repository/EF Core →
SQL Server → response → overview reload. A native confirmation appears before
DELETE. Labels, focus outlines, semantic HTML, status messages and an alert for
errors support keyboard and screen reader use.

## Verification

Run from the repository root:

```powershell
dotnet test Portfolio.slnx
```

The xUnit integration tests use temporary SQL Server databases with unique names.
The SQL login needs permission to create and drop those test databases.
Set `PORTFOLIO_TEST_CONNECTION` to use a separate SQL Server test connection.
Never point a manual delete command at your portfolio database.

Run from `frontend`:

```powershell
npm test
npm run build
```

The dependency-free client tests can also run from the root with
`node --test frontend/tests/*.test.js`. They check response handling, 401/403
messages, validation, cancellation and both resources' write methods. These
mock-fetch checks do not prove a database write succeeded; use the integration
tests and browser scenarios for that.

### Browser scenarios for Brightspace

1. Open both public lists and a detail from each. Enter an unknown ID and an
   unknown browser route. Use DevTools network throttling to inspect loading.
   Stop the API briefly to inspect the retry message; restart it afterward.
   An empty list can be checked in a separate empty test database.
2. Register a Gast, sign in, reload and confirm the same account and role.
   Sign out and confirm the session disappears.
3. In DevTools Console at the React origin, run this valid protected request:

```javascript
const response = await fetch("/api/projects", {
  method: "POST",
  credentials: "include",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify({
    title: "Permission check",
    type: "Test",
    description: "A valid DTO for the authorization check."
  })
});
console.log(response.status);
```

Without login this must return 401. Repeat as Gast for 403.
Avoid running this diagnostic as Editor/Admin unless you want to create an item.

4. As Editor, create a project and a blog post, reload and open their details.
   Edit both, reload and check the saved values. Cancel a delete, then confirm
   a delete and reload. Repeat a successful write as Admin.
5. With DevTools Slow 3G enabled, change between detail IDs quickly. Only the
   currently selected item should remain visible.
6. Capture the request method, URL, payload and response for one GET and one
   write. Redact passwords and cookie values from screenshots.

## Cookies and CSRF

The local Development cookie uses `HttpOnly`, `SameSite=Lax` and
`SecurePolicy=SameAsRequest` so the local HTTP proxy can be used. Other
environments require a Secure cookie.

Azure routes browser traffic through HTTPS to the frontend, then forwards API
requests over HTTPS to the private API ingress. The browser uses a single origin.
The API checks the CSRF token for POST, PUT, PATCH and DELETE requests,
including registration, login and logout. Authorization runs first, so requests
without the required session or role still receive 401 or 403. An otherwise
permitted write without a valid CSRF token receives 400. Identity and antiforgery
cookies use HttpOnly and SameSite=Lax, and require Secure in production.

Passwords exist only as transient form values and request bodies. Neither
passwords nor session tokens are stored in localStorage or sessionStorage.
Do not log credentials or expose database secrets through Vite environment
variables.

## Sources

- The assignment 5 rubric and WPFW lessons 9 and 10 supplied with the task.
- [React useEffect](https://react.dev/reference/react/useEffect)
- [React Router declarative installation](https://reactrouter.com/start/declarative/installation)
- [Vite guide](https://vite.dev/guide/)
- [Vite proxy configuration](https://vite.dev/config/server-options#server-proxy)
- [ASP.NET Core antiforgery](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery)
