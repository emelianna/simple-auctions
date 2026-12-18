# Simple Auctions

Auktions-API i C#/.NET 10 Minimal API med MySQL och explicita SQL-frågor (MySqlConnector). Kursprojekt i Test, integration och leverans. Vi har vidareutvecklat lärarens startkod med tester på tre nivåer, nya regler, nya endpoints, CI i GitHub Actions och driftsättning på Render.

## Driftsatt API

Adress: https://simple-auctions-vlgw.onrender.com/

Prova till exempel `GET https://simple-auctions-vlgw.onrender.com/api/auctions`. API:et körs på Renders gratisnivå, så det första anropet efter en stunds vila kan ta upp till en minut.

Deploy sker automatiskt vid push till `main`, men bara när alla säkerhetskontroller och tester är gröna. Efter deployen anropar pipelinen API:et och kräver svaret 200. Anslutningen till molndatabasen finns bara i Render som miljövariabeln `ConnectionStrings__AuctionDatabase`, inte i koden. Mer i `docs/pipeline.md`.

## Starta API:et lokalt

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (till exempel MySQL 8.4).

1. Klona repot och gå till rotmappen.
2. Kör `simple-auctions/Database/script.sql` i din SQL-klient. Skriptet skapar databasen `simple_auctions`, tabellerna och plattformarna.
3. Skapa ett eget databaskonto med ett administratörskonto. Välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'localhost' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'localhost';
```

Kör du MySQL i Docker använder du `'auctionuser'@'%'` och rätt port i anslutningen.

4. Ange anslutningen med user-secrets och starta:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;" --project simple-auctions
dotnet run --project simple-auctions
```

API:et kör på `http://localhost:5000`. Anslutningen kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`. Inga riktiga anslutningsuppgifter checkas in.

## Förbered testdatabasen

Integrationstesterna tömmer tabellerna före varje test. De får därför aldrig köras mot `simple_auctions`, bara mot den separata testdatabasen `simple_auctions_test` med kontot `auctionuser_test`. Testerna stoppar själva om databasen eller kontot har ett annat namn.

1. Kör `simple-auctions.Tests/TestDatabase/test-database.sql` med ett administratörskonto. Det skapar testdatabasen och samma tabeller som `script.sql`.
2. Öppna `simple-auctions.Tests/TestDatabase/test-auctionuser.sql`, kopiera de två satserna till en MySQL-konsol, byt lösenordet där och kör dem. Ändra inte filen, då hamnar lösenordet i git.
3. Lägg anslutningen i miljövariabeln `SIMPLE_AUCTIONS_TEST_CONNECTION_STRING`, med samma lösenord:

Git Bash (bara det öppna fönstret):

```bash
export SIMPLE_AUCTIONS_TEST_CONNECTION_STRING='Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser_test;Password=ditt-testlosenord;'
```

Windows (permanent, starta om terminal och IDE efteråt):

```bash
setx SIMPLE_AUCTIONS_TEST_CONNECTION_STRING "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser_test;Password=ditt-testlosenord;"
```

Använd enkla citattecken i Git Bash om lösenordet innehåller `$` eller `!`.

**Felsökning**
- Fel om att anslutningssträngen har fel format: kontrollera att alla delar finns med, till exempel `Password=`.
- `Access denied for user`: lösenordet i variabeln stämmer inte med kontot i MySQL.

## Kör testerna

Tre testnivåer:
- **Enhetstester** (xUnit och NSubstitute), projektet `simple-auctions.Tests`: regler och endpoints med fejkade repositories. Ingen databas behövs.
- **Integrationstester** (xUnit mot testdatabasen), projektet `simple-auctions.IntegrationTests`: SQL i repositories och hela HTTP-anrop via WebApplicationFactory. Kräver testdatabasen ovan.
- **API-tester** (Postman och Newman), mappen `postman/`: riktiga anrop mot ett körande API, bland annat inloggning, utloggning och nekad åtkomst.

Från rotmappen:

```bash
dotnet test simple-auctions.Tests
dotnet test simple-auctions.IntegrationTests
```

API-testerna: starta API:et (se ovan) och kör en samling i taget med Newman:

```bash
npm install -g newman
newman run postman/users.postman_collection.json
```

Alla samlingar använder variabeln `BASE_URL` (förvald `http://localhost:5000`). Varje samling skapar sin egen testdata i en Setup-mapp, så de kan köras om och i valfri ordning. Samlingarna som testar admin behöver admin-kontot från `simple-auctions.Tests/TestDatabase/seed-admin.sql`. Kör den filen bara mot en lokal databas eller testdatabas, aldrig mot molndatabasen.

## CI i GitHub Actions

Workflow: `.github/workflows/ci.yml`, med deployen i `.github/workflows/deploy.yml`. Körs vid PR mot `dev` och vid push till `main`.

Först körs säkerhetskontrollerna: Dependency Check (sårbara NuGet-paket) och Secret Scan (gitleaks) parallellt, och sedan SAST (CodeQL). Därefter tre testjobb i ordning, där nästa bara startar om det förra är grönt: enhetstester, integrationstester (mot en MySQL-container) och API-tester (Newman mot API:et och en egen MySQL-container). Testresultaten sparas som artefakter och sammanfattas på körningens sida. Vid push till `main` körs till sist deployen till Render.

En PR till `dev` kan bara mergas när alla sex checkar är gröna, branchen är uppdaterad med `dev` och någon annan har granskat den. `main` kräver en PR med två godkännanden. Mer i `docs/pipeline.md`.

## Våra regler (ändringar mot lärarens specifikation)

Hela listan finns i `docs/krav-och-regler.md`. De viktigaste:
- Auktionstyp: engelsk auktion (stigande bud) kombinerad med köp nu.
- Ett nytt bud måste vara minst 5 % högre än högsta budet.
- Ett köp nu-bud är undantaget från 5 %-regeln. Budet sparas till köp nu-priset och auktionen får status Sold.
- Säljaren kan inte buda på sin egen auktion, och bara pågående auktioner tar emot bud.
- Inga bud efter sluttiden.
- Om två bud kommer samtidigt på samma auktion prövas de ett i taget, så bara giltiga bud sparas.
- En auktions sluttid får ligga högst 7 dagar fram. Lärarens exempel med år 2030 ger därför 400.
- Lösenord måste ha 8 till 128 tecken.
- En sluttid utan tidszon tolkas som UTC.
- Saknad eller trasig request body ger 400, inte 500.
- En auktion har status Ongoing, Ended, Sold eller Cancelled. Startpriset är minst 1.
- En admin kan avbryta en pågående auktion. Den får då status Cancelled och buden finns kvar.

## Endpoints

Lärarens endpoints:
- POST /api/users: registrera användare
- GET /api/users/{id}: visa egen användare (inloggning krävs)
- POST /api/auth/login: logga in
- GET /api/auth/login: kontrollera inloggning
- DELETE /api/auth/login: logga ut
- GET /api/auctions: lista auktioner
- GET /api/auctions/{id}: visa auktion, bud och resultat
- POST /api/auctions: skapa auktion
- GET /api/auctions/{id}/bids: visa bud
- POST /api/auctions/{id}/bids: lägg bud

Nya:
- GET /api/auctions/my-auctions: mina auktioner, alla lägen, med antal bud och högsta bud (inloggning krävs)
- GET /api/auctions/my-bids: auktioner jag har budat på, även avslutade (inloggning krävs)
- POST /api/auctions/{id}/cancel: admin avbryter en auktion (inloggning krävs, 403 om man inte är admin)
- GET /api/platforms: lista plattformar
- GET /api/auctions tar emot `sort`, `status` och `platformId` som query-parametrar

Exempel på body för att skapa en auktion:

```json
{ "platformId": 1, "name": "En gammal synt", "description": "Fungerar, lite repig", "endTime": "ÅÅÅÅ-MM-DDT12:00:00Z", "startAmount": 100, "buyNowAmount": 500 }
```

Byt `ÅÅÅÅ-MM-DD` mot ett datum inom 7 dagar från idag. Ett datum som redan har passerat, eller som ligger mer än 7 dagar fram, ger 400. `platformId` måste finnas, se GET /api/platforms. `description`, `startAmount` (1 om det utelämnas) och `buyNowAmount` får utelämnas.

## Dokumentation

- `docs/krav-och-regler.md`
- `docs/testplan.md`
- `docs/testmanus.md`
- `docs/avvikelser.md`
- `docs/pipeline.md`
- `docs/arbetsfordelning.md`
- `docs/begransningar-och-risker.md`

## Avgränsning

Samma som i lärarens README: sessioner i processens minne, försvinner vid omstart. Produktionsautentisering, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. Se också `docs/begransningar-och-risker.md`.
