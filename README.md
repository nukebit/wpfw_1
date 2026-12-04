# Portfolio van Brian Arjun

Mijn WPFW portfolio bestaat uit een frontend met React, een API met ASP.NET Core en een database met SQL Server. Ik gebruikte het MovieLab voorbeeld voor de opbouw van de frontend. [Live portfolio](https://brianarjun.com)

## Lokaal starten met Docker Compose

Start Docker Desktop met Linuxcontainers. Kopieer .env.example naar .env en vul MSSQL_SA_PASSWORD in met een eigen SQL Server wachtwoord. Het wachtwoord moet minimaal twaalf tekens hebben, met hoofdletters, kleine letters, cijfers en een speciaal teken. Gebruik enkele aanhalingstekens als het wachtwoord een $ of # bevat.

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up --build -d
docker compose ps
```

Open http://127.0.0.1:8080. De API past de EF Core migraties toe zodra SQL Server klaar is. Bij een lege database worden voorbeeldgegevens toegevoegd. Nginx levert de frontend en stuurt /api door naar de API.

Registreer testaccounts op de site. Nieuwe accounts krijgen de rol Gast. Geef een geregistreerd account de rol Editor of Admin met het beheercommando en log opnieuw in.

```powershell
docker compose exec api dotnet PortfolioApi.dll --assign-role editor@example.test Editor
docker compose exec api dotnet PortfolioApi.dll --assign-role admin@example.test Admin
```

Bezoekers en gasten kunnen projecten en blogposts lezen. Editors en admins kunnen beide aanmaken, wijzigen en verwijderen.

### Gegevens behouden

Maak als Editor een project of blogpost aan en bewaar de URL. Vervang de containers en open hetzelfde item opnieuw. Het volume database-data bewaart de gegevens.

```powershell
docker compose ps -q
docker compose down
docker compose up -d
docker compose ps -q
```

## Lokaal starten zonder Docker Compose

Gebruik .NET SDK 10, Node.js 22.12 of hoger en SQL Server. De standaardverbinding gebruikt Windows authenticatie met WpfwPortfolioDb op localhost. Stel zo nodig ConnectionStrings__PortfolioDatabase in of gebruik backend/appsettings.Local.json.

```powershell
dotnet run --project backend
```

Open een tweede terminal voor React.

```powershell
cd frontend
npm install
npm run dev
```

Vite stuurt /api door naar http://localhost:5074. Het portfolio opent op http://127.0.0.1:5173. Met dotnet run --project backend -- --assign-role editor@example.test Editor kun je ook buiten Compose een rol toekennen.

De browser bewaart de aanmelding in een HttpOnly cookie. Lokaal werkt die via de Vite proxy. Op Azure gebruikt de website HTTPS en is de cookie Secure. De API controleert schrijfacties met een CSRF token.

## Testen

Voer de backendtests uit vanaf de hoofdmap. Ze maken tijdelijke SQL Server databases aan. Gebruik PORTFOLIO_TEST_CONNECTION voor een aparte testverbinding met rechten om die databases aan te maken en te verwijderen.

```powershell
dotnet test Portfolio.slnx
cd frontend
npm run build
```

## Publiceren op Azure

De workflow draait de backendtests, de frontendtests, de productiebuild en de controle op gegevensbehoud in Docker Compose. Bij een handmatige run vanaf main met publiceren ingeschakeld, bouwt hij de twee images en zet ze via Azure Container Registry op Azure Container Apps. [Workflow voor het portfolio](.github/workflows/portfolio.yml)

De omgeving production bevat AZURE_DEPLOYMENT voor de Azure instellingen en gebruikt OIDC om in te loggen. De API krijgt de databaseverbinding via het secret sql-connection. Voer bij een nieuwe database of schemawijziging de migraties uit met een beheerverbinding.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:ConnectionStrings__PortfolioDatabase = Read-Host 'Azure SQL beheerverbinding' -MaskInput
try {
    dotnet run --project backend --no-launch-profile -- --initialize-database
} finally {
    Remove-Item Env:ConnectionStrings__PortfolioDatabase, Env:ASPNETCORE_ENVIRONMENT
}
```

Start daarna Check and publish portfolio vanuit GitHub Actions. Controleer de site en open een detailpagina direct via de URL. De Azure database bewaart de gegevens bij een nieuwe publicatie.
