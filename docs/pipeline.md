# Pipeline och deployment

Pipelinen bygger API:et, kör säkerhetskontroller och tester på tre nivåer och driftsätter till Render när allt är grönt. Den finns i `.github/workflows/ci.yml` (kontroller och tester) och `.github/workflows/deploy.yml` (driftsättning).

**Driftsatt API:** https://simple-auctions-vlgw.onrender.com

## Översikt

| Händelse | Vad som körs |
|---|---|
| Pull request mot `dev` | Alla kontroller och tester. Deploy hoppas över. |
| Push till `main` (merge från `dev`) | Alla kontroller och tester igen, sedan deploy till Render om allt är grönt. |

```mermaid
flowchart LR
    A[Secret Scan] --> C[SAST]
    B[Dependency Check] --> C
    C --> D[Unit Tests] --> E[Integration Tests] --> F[API Tests]
    D --> G[Test report]
    E --> G
    F --> G
    F --> H["Deploy (bara push till main)"]
```

Principen är att billiga och kritiska kontroller körs först. Varje jobb startar bara om jobben före är gröna (`needs:`), så inga tester körs på kod som inte klarar säkerhetskontrollerna, och ingenting driftsätts som inte klarat allt. Testrapporten väntar på alla tre testjobben och körs även när ett av dem är rött (`if: !cancelled()`), men inte om körningen avbryts.

SAST och alla testjobb bygger hela solution (`dotnet build SimpleAuctions.slnx`), så även testprojekt som inte körs i jobbet måste kompilera.

Workflowet har bara läsrättigheter (`permissions: contents: read`). Bara SAST-jobbet får dessutom skriva säkerhetsresultat.

## Kontroller

### Secret Scan (gitleaks)
Söker igenom **hela git-historiken** på alla brancher efter hemligheter som lösenord och nycklar, inte bara de senaste filerna. Fynd döljs i loggen (`--redact`). Bevisat med en falsk GitHub-token i en separat PR (#61), som blev röd med värdet maskerat och sedan stängdes utan merge.

### Dependency Check (dependency gate)
`dotnet restore -warnaserror:NU1900,NU1903,NU1904,NU1905`

**Regel (beslutad i gruppen 2026-12-14):** bygget stoppas vid sårbara paket med **hög eller kritisk** allvarlighet, även indirekta paket. Det stoppas också om sårbarhetskontrollen inte kunde köras, så att ett uteblivet svar inte räknas som säkert. Låg och medel visas som varningar, eftersom ett indirekt paket kan sakna rättning och annars skulle stoppa alla PR:er. Ett extra steg listar vilka paket det gäller. Bevisat i PR #59: med det sårbara paketet Newtonsoft.Json 12.0.1 (hög) blev jobbet rött och testjobben hoppades över.

### SAST (CodeQL)
Statisk kodanalys med CodeQL. Projektet byggs i jobbet (`build-mode: manual`), så att CodeQL ser hela bygget. CodeQL blir inte rött av fynd på egen hand, så ett eget steg hämtar öppna larm via GitHubs API och stoppar bygget vid **hög eller kritisk** allvarlighet, samma regel som dependency gaten. Ett avfärdat larm med motivering räknas inte.

**Känd begränsning:** CodeQL ser inte användarens indata i endpoints som registreras som metoder, och så är alla våra endpoints skrivna. Se Risk 5 i `docs/begransningar-och-risker.md`. Åtgärd: integrationstestet TM-AUTH-23 försöker SQL-injektion i inloggningen.

### Enhetstester
`simple-auctions.Tests` med xUnit och NSubstitute. Ingen databas behövs, eftersom repositories fejkas.

### Integrationstester
`simple-auctions.IntegrationTests` mot en riktig MySQL 8.4 i en container som skapas för varje körning och slängs efteråt. Tabellerna skapas från `test-database.sql`. Körs i tidszonen `Europe/Stockholm`, samma som på våra datorer. Det skyddar mot att tidszonsfelet TM-AUC-19 kommer tillbaka: med svensk tid blir integrationstestet rött om rättningen tas bort, på runnerns UTC hade det varit grönt (bevisat i PR #58).

### API-tester (Postman/Newman)
API:et startas mot en egen MySQL-container (schema från `script.sql`, samma som appen använder, plus ett testkonto för admin). Alla Postman-samlingar i `postman/` körs med Newman. Nya samlingar körs automatiskt. Alla samlingar körs även om någon blir röd, så att alla fel syns i samma körning. API:et körs i Development, så sessionscookien är inte Secure och fungerar över http mot `localhost`. Jobbet hittade två riktiga fel som de andra testerna missade: 500 i stället för 400 vid saknad eller trasig body (TM-AUTH-10, rättat i PR #42) och tidszonsfelet TM-AUC-19, tid utan tidszon (rättat i PR #47). Se `docs/avvikelser.md`.

Enhets- och integrationstesterna körs med `TreatNoTestsAsError=true`, så jobbet blir rött om inga tester hittas, till exempel efter ett omdöpt projekt.

## Testresultat

Varje testjobb laddar upp sina resultat som artefakter, även när testerna är röda. De finns längst ner på körningens sida i GitHub Actions:

| Jobb | Format | Artefakt |
|---|---|---|
| Unit Tests | TRX och täckningsgrad (Cobertura XML) | `unit-test-results` |
| Integration Tests | TRX och täckningsgrad (Cobertura XML) | `integration-test-results` |
| API Tests | JUnit XML, en fil per Postman-samling | `api-test-results` |

Jobbet **Test report** läser filerna och skriver en sammanfattning direkt på körningens sida: totalt, godkända och misslyckade per jobb, täckningsgrad (andel kodrader som körts) för enhets- och integrationstesterna, plus en lista över tester som misslyckats.

### Täckningsgrad (coverage)
Enhets- och integrationstesterna körs med `--collect:"XPlat Code Coverage"` (`coverlet.collector`, PR #87). Bara rapport, ingen gräns som stoppar bygget: siffran visar vad som saknar tester, och en gräns kan locka till tester som kör kod utan att kontrollera något. API-testerna mäts inte, eftersom API:et körs som en egen process.

Första mätningen (2026-12-16): enhetstesterna **34,3 %**, integrationstesterna **85,3 %**. Enhetstesterna ligger lägre med avsikt: repositories (SQL) och `Program.cs` testas mot en riktig databas i integrationstesterna, eftersom ett enhetstest med fejkad databas bara skulle testa fejken.

## Deployment

### Molntjänst
API:et körs på **Render** som en Web Service med Docker, gratisnivån, region Frankfurt (EU Central). Tjänsten ligger på Daniels Render-konto, eftersom gratisnivån bara tillåter en medlem per konto. **Auto-Deploy är avstängt**, så Render driftsätter aldrig på egen hand. Bara pipelinen startar en deploy, och bara efter godkända kontroller.

### Image (Dockerfile)
- **Multi-stage:** bygger med `sdk:10.0` och kör med `aspnet:10.0`. Den färdiga imagen innehåller bara runtime och den publicerade appen (Release), inte SDK:n eller källkoden.
- **Icke-root:** API:et körs som användaren `app` (`USER $APP_UID`), så den som tar över appen får så få rättigheter som möjligt.
- **Port:** läses från miljövariabeln `PORT`, som Render sätter.
- **Inga hemligheter i imagen:** anslutningen till databasen läses från en miljövariabel i Render (se Miljöinställningar och secrets).

### Flödet
1. En PR från `dev` mergas till `main`. Pushen startar `ci.yml`.
2. Alla sex kontroller och tester körs igen.
3. Jobbet **Deploy** anropar `deploy.yml`. Det kör bara vid push till `main` och bara om alla sex jobben är gröna.
4. **Starta deploy:** Renders deploy hook anropas med `&ref=<commit-SHA>`, så att Render bygger exakt den commit som CI har testat. Render svarar med ett deploy-ID.
5. **Vänta på rätt version:** jobbet frågar Renders API var 10:e sekund (högst 60 gånger) vilken status just den deployen har. `live` går vidare, ett felstatus (till exempel `build_failed`) gör jobbet rött direkt. Utan det här steget skulle smoke testet kunna testa den gamla versionen, som svarar medan den nya byggs.
6. **Smoke test:** `GET /api/auctions` på den publika adressen ska ge 200. Det visar att appen kör, når molndatabasen och svarar. Bara läsande anrop, så ingen data i drift ändras.

**Concurrency:** deployjobben delar gruppen `render-production` med `cancel-in-progress: false`. Två merges tätt inpå varandra köar i stället för att deploya samtidigt, och en pågående deploy avbryts aldrig halvvägs.

### Databasen i drift
Tabellerna i molndatabasen skapades manuellt med `script.sql` (2026-12-15), inte av pipelinen. Skälen: `CREATE TABLE IF NOT EXISTS` ändrar inte tabeller som redan finns, och CI ska inte kunna röra riktig data av misstag. `event_scheduler` är på, så att auktioner byter status när sluttiden passerats. Testskripten, till exempel `seed-admin.sql` med ett känt lösenord, körs aldrig mot molndatabasen.

### Första driftsättningen
2026-12-16, merge av `dev` till `main` (PR #81, commit `bb563ac`): hela kedjan och deployen var gröna på cirka 7 minuter, varav deployjobbet tog 48 sekunder. Deployen syns i GitHub under Deployments, miljön `production`.

### Om en deploy misslyckas
Deployjobbet blir rött, och den tidigare versionen fortsätter köras, eftersom Render bara byter till den nya när den är `live`. Gå tillbaka manuellt på något av två sätt:
- **Renders deployhistorik:** välj en tidigare lyckad deploy och "Rollback". På gratisnivån går det bara till de två senaste deployerna. En rollback i Render stänger också av Auto-Deploy, vilket redan är avstängt hos oss.
- **Git:** revert av ändringen på `dev` och en ny merge till `main`. Då går den gamla koden genom alla kontroller igen.

En rollback återställer koden, inte databasen.

## Miljöinställningar och secrets

Inga riktiga lösenord eller nycklar finns i källkoden.

| Var | Namn | Innehåll |
|---|---|---|
| Render, miljövariabel | `ConnectionStrings__AuctionDatabase` | Anslutningen till molndatabasen. Läses av appen som `ConnectionStrings:AuctionDatabase`. |
| GitHub, miljön `production`, secret | `RENDER_DEPLOY_HOOK_URL` | Deploy hooken. Kan genereras om i Render om den läcker. |
| GitHub, miljön `production`, secret | `RENDER_API_KEY` | Nyckel med **bara behörigheten Deploys: Read**. Används bara för att läsa deploy-status, själva deployen startas med hooken. |
| GitHub, miljön `production`, variabel | `RENDER_SERVICE_ID` | Tjänstens ID, inte känsligt. |
| GitHub, miljön `production`, variabel | `API_HEALTH_URL` | Adressen som smoke testet anropar (`/api/auctions`), inte känslig. |

- Miljön `production` får **bara användas från `main`**. Ett workflow på en annan branch kan alltså inte läsa hooken eller API-nyckeln, inte ens om någon ändrar YAML-filen.
- Anslutningen till molndatabasen finns bara i Render. En tidigare GitHub-secret med samma värde togs bort, eftersom ingen pipeline använder den. Ett ställe mindre med lösenordet.
- **Testdatabaserna i CI** behöver inga secrets. Varje jobb får en ny MySQL-container som slängs efter körningen, nås bara inifrån runnern och innehåller ingen riktig data. Lösenorden står därför medvetet i klartext i `ci.yml`, med en kommentar om att de inte är riktiga hemligheter.
- **Lokalt** läggs anslutningen i `dotnet user-secrets`, som README beskriver.

## Skydd av brancherna

**`dev`:** merge kräver en pull request med en granskning, att branchen är uppdaterad mot `dev`, och sex gröna checkar: Secret Scan, Dependency Check, SAST (CodeQL), Unit Tests, Integration Tests och API Tests. Alla sex är obligatoriska, eftersom en check som hoppats över räknas som godkänd. Med bara testjobben obligatoriska skulle en röd säkerhetskontroll alltså inte stoppa en merge.

**`main`:** merge kräver en pull request med två godkännanden. Ingen kan gå förbi reglerna, inte heller repots ägare, och force push och radering är blockerade. `main` har inga obligatoriska checkar, eftersom CI inte körs på PR:er mot `main`. Skyddet är i stället att hela kedjan körs igen vid push till `main` och stoppar deployen om något är rött. Regel: bara `dev` mergas till `main`.

## Säkerhetsfynd och åtgärder

- **SAST ser inte våra endpoints (Risk 5):** se SAST ovan. Åtgärd: integrationstestet TM-AUTH-23.
- **För korta lösenord (Risk 1):** vid manuell testning (TM-USER-08) godkändes lösenord med 1 tecken. Åtgärd: minst 8 tecken, byggt test-först i PR #27, med gränsvärdestesterna TM-USER-22 (7 tecken, nekas) och TM-USER-23 (8 tecken, godkänns) i CI. Möjlig förbättring: 15 tecken enligt NIST.
- **Testadmin med känt lösenord:** `seed-admin.sql` körs bara i API-testjobbet och aldrig mot molndatabasen (se Databasen i drift). gitleaks fångar inte den här filen, så skyddet är rutinen.

Fler risker står i `docs/begransningar-och-risker.md`.

## Kända begränsningar

- **Utloggning vid omstart:** sessionerna och nycklarna till sessionscookien finns bara i containerns minne och filsystem. Vid ny deploy, omstart eller när tjänsten vaknar blir alla användare utloggade.
- **Gratisnivån somnar** efter 15 minuter utan trafik. Första anropet efter det tar ungefär en minut.
- **En enda miljö:** det finns ingen test- eller staging-miljö mellan CI och drift.
- **Debug testas, Release driftsätts:** testerna i CI körs på Debug-bygget, medan Dockerfilen publicerar Release.
- **API-nyckeln** kan begränsas till behörighet och arbetsyta i Render, men inte till en enskild tjänst. Kontot har bara den här tjänsten. Nyckeln återkallas efter kursen.
- **SAST** ser inte indata i våra endpoints, se Kontroller ovan och Risk 5.

## Nästa steg och förbättringar

- **Mutationstestning** (till exempel Stryker.NET): visar om testerna faktiskt upptäcker ändringar i koden, inte bara om raderna körs.
- **Testa Release-bygget** i CI (`-c Release`), så att det som testas är det som driftsätts.
- **Flera miljöer:** dev → test/staging → produktion, var och en med egen databas.
- **Sessioner som överlever en omstart:** spara nycklarna till sessionscookien utanför containern.
- **Snabbare SAST:** `build-mode: none` gör att CodeQL bara analyserar det som ändrats, mot att analysen blir något mindre exakt.
