# Portfolio van Brian Arjun

Mijn WPFW portfolio gebruikt React, ASP.NET Core en SQL Server. [Live portfolio](https://brianarjun.com)

## Lokaal starten met Docker Compose

Start Docker Desktop. Kopieer `.env.example` naar `.env` en vul `MSSQL_SA_PASSWORD` in met een eigen wachtwoord. Gebruik minimaal twaalf tekens, met hoofdletters, kleine letters, cijfers en een speciaal teken. Zet het wachtwoord tussen enkele aanhalingstekens als het een `$` of `#` bevat.

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up --build -d
docker compose ps
```

Open [localhost:8080](http://127.0.0.1:8080). De API maakt de tabellen aan en voegt voorbeeldgegevens toe als de database leeg is.

Een nieuw account heeft de rol Gast en kan lezen. Gebruik na registratie een van deze opdrachten om een account te laten schrijven. Log daarna opnieuw in.

```powershell
docker compose exec api dotnet PortfolioApi.dll --assign-role editor@example.test Editor
docker compose exec api dotnet PortfolioApi.dll --assign-role admin@example.test Admin
```

### Gegevensbehoud controleren

Maak als Editor een project aan en bewaar de link. Start de containers opnieuw met de opdrachten hieronder en open dezelfde link. Het volume `database-data` bewaart het project.

```powershell
docker compose ps -q
docker compose down
docker compose up -d
docker compose ps -q
```

## Zonder Docker starten

Gebruik .NET SDK 10, Node.js 22.12 of hoger en SQL Server. De API gebruikt standaard Windows authenticatie en database `WpfwPortfolioDb`. Je kunt de verbinding instellen via `ConnectionStrings__PortfolioDatabase` of `backend/appsettings.Local.json`.

```powershell
dotnet run --project backend
```

Open een tweede terminal.

```powershell
cd frontend
npm install
npm run dev
```

Open [localhost:5173](http://127.0.0.1:5173). Vite stuurt `/api` door naar poort 5074. Zonder Docker kun je rollen toekennen met `dotnet run --project backend -- --assign-role editor@example.test Editor`.

De browser bewaart de aanmelding in een HttpOnly cookie. Lokaal werkt die via de Vite proxy. Op Azure gebruikt de website HTTPS en is de cookie Secure. De API controleert schrijfacties met een CSRF token.

## Testen

Voor de backendtests kun je via `PORTFOLIO_TEST_CONNECTION` een SQL Server verbinding opgeven die tijdelijke databases mag aanmaken en verwijderen.

```powershell
dotnet test Portfolio.slnx
cd frontend
npm run build
```

## Publiceren op Azure

Open **Actions**, kies **Check and publish portfolio** en start de workflow op `main`. GitHub voert eerst de backendtests uit en bouwt React in de frontendcontainer. Daarna publiceert de workflow de twee images en werkt hij de Container Apps bij. [Workflow](.github/workflows/portfolio.yml)

GitHub gebruikt `AZURE_DEPLOYMENT` in de omgeving `production` en logt in met OIDC. De API leest de databaseverbinding uit het Azure secret `sql-connection`. Voer voor een nieuwe database of schemawijziging eerst de migraties uit met een beheerverbinding.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:ConnectionStrings__PortfolioDatabase = Read-Host 'Azure SQL beheerverbinding' -MaskInput
try {
    dotnet run --project backend --no-launch-profile -- --initialize-database
} finally {
    Remove-Item Env:ConnectionStrings__PortfolioDatabase, Env:ASPNETCORE_ENVIRONMENT
}
```

Maak na de eerste publicatie online een project aan en bewaar de link. Publiceer daarna een kleine zichtbare wijziging. Open dezelfde link na de tweede publicatie en controleer of de wijziging zichtbaar is en het project er nog staat.
