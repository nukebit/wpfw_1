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

## Onderbouwing van mijn architectuur

### Les 10, React en CRUD

**Hoe het in de les werkt.** Op dia 17, 20 en 23 zie je dat `MoviesPage` de films load, de state bijhoudt en `MovieForm` opent. De form geeft de invoer terug met `onSave`. Daarna kiest `MoviesPage` of die een film toevoegt of wijzigt met `saveMovie`. De les gebruikt ook al een gedeelde `api/client.js` voor de requests.

**Wat ik anders doe.** `ProjectsPage` en `BlogPostsPage` geven zelf door welke API functies, form en kaart bij die pagina horen. De code voor laden en foutmeldingen zit in `useApiResource`. `ResourceManager` opent de form, regelt de save en load de lijst daarna opnieuw. `ContentForm` krijgt de inputs via props. Daardoor kan een project een projecttype hebben en een blogpost een publicatiedatum, terwijl de formopbouw gedeeld is.

**Waarom ik dit zo heb gedaan.** Projecten en blogposts hebben dezelfde stappen bij saven en verwijderen. Als ik de buttons tijdens een save wil blokkeren, hoef ik die change maar een keer te maken. Het nadeel is dat ik meer files moet openen om een actie te volgen. In `ProjectsPage` zie ik welke functies bij projecten horen. In `ResourceManager` zie ik wanneer die functions worden aangeroepen. Als blogposts later een eigen actie krijgen, zoals publiceren, zou ik die in `BlogPostsPage` zetten.

Ik kan de hook ook los gebruiken. `ProjectPage` gebruikt `useApiResource` om een project te loaden. Het `useEffect` draait als de pagina opent of het id verandert. Bij een save start de gebruiker de actie zelf met een klik en gaat de invoer via `onSave` verder.

#### Dataflow bij een nieuw project

1. `ProjectsPage` geeft de projectform en de API functies door aan `ResourceManager`.
2. De form bewaart de invoer in state. Als de invoer klopt, geeft `onSave` die door.
3. `ResourceManager` kiest de functie voor toevoegen. `api/projects.js` kiest `POST /api/projects` en `api/client.js` stuurt het request.
4. De backend checkt de rol en de invoer. Daarna save de API het project met EF Core in SQL Server.
5. Na een geslaagde save load React de lijst opnieuw met `GET /api/projects` en toont het nieuwe project.

### Les 11, Docker Compose

**Hoe het in de les werkt.** MovieLab start de frontend, API en database samen met Docker Compose. Op pagina 22 gebruikt het voorbeeld PostgreSQL met een volume. De database is op de laptop ook bereikbaar via poort `5433`.

**Wat ik anders doe.** Ik heb SQL Server gehouden, zoals bij opdracht 6 mag. Mijn API bereikt SQL Server via `database:1433` binnen Compose. Ik zet de databasepoort niet open op mijn laptop. Voor het bewaren van de gegevens gebruik ik net als in de les een volume. Bij mij heet dat `database-data`.

**Waarom ik dit zo heb gedaan.** Ik kan mijn bestaande databasekoppeling en migrations hergebruiken. Ook hoef ik op mijn laptop geen poort vrij te houden voor de database, omdat de API er via het Compose netwerk al bij kan.

### Les 12, GitHub Actions en Azure

**Hoe het in de les werkt.** Op pagina 42 heeft MovieLab drie jobs. `verify` doet de tests en de React build. `publish` stuurt de images naar Azure Container Registry. `deploy` voert de migration uit en werkt de Container Apps bij.

**Wat ik anders doe.** Mijn workflow heeft twee jobs. `check` voert de controles uit. Daarna bouwt en pusht `publish` de images en werkt diezelfde job de Container Apps bij. Als het databaseschema verandert, voer ik de migration zelf uit met `--initialize-database`.

**Waarom ik dit zo heb gedaan.** Voor mijn portfolio kan ik het bouwen, pushen en uitrollen van de images in een job terugvinden. Bij een schema change moet ik wel zelf zorgen dat de migration klaar is voordat ik publiceer. In de les zit die stap in de `deploy` job.
