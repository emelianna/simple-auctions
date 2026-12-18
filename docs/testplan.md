# Testplan

Senast uppdaterad 2026-12-16 (motivering per testnivå och prioritering av riskerna, beslut i gruppen). Samma dag: samtidiga bud åtgärdade i PR #79 och antal tester per nivå.

## Vad ska verifieras
- Att API:et följer lärarens specifikation (lärarens README) och våra egna regler (`docs/krav-och-regler.md`).
- Alla endpoints i README, plus de nya: Mina auktioner, Auktioner jag budat på, admin avbryter auktion (PR #66) och lista plattformar.
- Inloggning och utloggning, samt tillåten och nekad åtkomst (401 och 403).
- Budregler: minst 5 % höjning, belopp större än 0, högst två decimaler, inga bud efter sluttid.
- Köp nu-bud är undantagna från 5 %-regeln, och auktionen får status Sold. Säljaren kan inte buda på sin egen auktion, och bara pågående auktioner tar emot bud (PR #71).
- Regler för auktioner: namn 1–200 tecken, sluttid i framtiden och högst 7 dagar fram, tid utan tidszon tolkas som UTC.
- Registrering: giltig e-post, lösenord 8–128 tecken.

## Prioriterade risker
Riskerna och deras sannolikhet och konsekvens står i `docs/begransningar-och-risker.md`:
- Risk 1: lösenord kräver bara 8 tecken
- Risk 2: användar-id:n och hela budhistoriken syns utan inloggning
- Risk 3: kantfallet exakt på sluttiden testas bara i regeln, inte i hela kedjan
- Risk 4: svarstiden kan avslöja vilka e-postadresser som är registrerade
- Risk 5: SAST (CodeQL) ser inte användarens indata i våra endpoints, så SQL-injektion via en endpoint skulle inte fångas av SAST-jobbet i CI. Skyddet i dag är `@`-parametrar i alla SQL-frågor och granskning av PR:er. Integrationstestet TM-AUTH-23 (PR #63) loggar in med e-posten `' OR '1'='1` och förväntar 401.
- Samtidiga bud (Risk 6): två bud samtidigt kunde båda godkännas. Åtgärdad 2026-12-16 i PR #79 (transaktion med radlås på auktionen). Integrationstesterna TM-BID-24 och TM-BID-25 skickar bud samtidigt.

Gruppens prioritering och hur varje risk testas:
1. Risk 5, SQL-injektion: hög konsekvens. Testas med TM-AUTH-23, och `@`-parametrar kontrolleras i granskningen av PR:er.
2. Risk 1, lösenord: gränsen testas med TM-USER-22 och TM-USER-23.
3. Risk 2, exponerade id:n: följer specifikationen och dokumenteras. Gäller nu också i drift.
4. Risk 3 och Risk 4: låg sannolikhet, dokumenteras.

Risk 6, samtidiga bud, är åtgärdad i PR #79 och testas med TM-BID-24 och TM-BID-25. Den står under Åtgärdade risker i `docs/begransningar-och-risker.md`.

## Testmetoder och varför

Gruppbeslut 2026-12-07: den som äger ett kort bestämmer vilka testnivåer som behövs. Valen står på respektive kort på Trello.

### Manuell/utforskande testning
- **Verktyg:** Postman (och DataGrip för att kontrollera databasen)
- **Vad den testar:** befintligt beteende i startkoden, med ekvivalensklasser och gränsvärden. Resultaten står i testmanus (TM-USER, TM-AUTH, TM-AUC, TM-BID, TM-MYAUC, TM-MYBID).
- **Varför:** hittar beteende som ingen tänkt på att testa. Så hittade vi lösenord med 1 tecken (TM-USER-08) och 500 i stället för 400 (AV-2).

### Enhetstest (med mockning)
- **Verktyg:** xUnit och NSubstitute
- **Vad den testar:** regler (UserRules, LoginRules, BidRules, UtcDateTimeOffsetConverter) och endpoints med fejkade repositories och fejkad session.
- **Varför:** snabba och utan databas, eftersom repositories fejkas. De körs först i CI och ger snabb återkoppling på reglerna.

### Integrationstest (testdatabas)
- **Verktyg:** xUnit mot MySQL, WebApplicationFactory (ApiFactory)
- **Vad den testar:** SQL-frågorna i repositories mot en riktig databas, och hela HTTP-anrop genom API:et.
- **Varför:** testar SQL:en och hela HTTP-kedjan mot riktig MySQL utan att röra riktig data. Här finns regressionstestet för tidszonsfelet (TM-AUC-19) och testet av SQL-injektion (TM-AUTH-23).

### API-test
- **Verktyg:** Postman, och Newman i CI
- **Vad den testar:** riktiga anrop mot ett körande API, bland annat inloggning med cookie, utloggning och nekad åtkomst. Varje samling skapar egen testdata i en Setup-mapp.
- **Varför:** testar API:et utifrån som en klient, med cookies och sessioner. I CI körs de mot ett riktigt körande API. De hittade två fel som de andra nivåerna missade: tidszonsfelet (TM-AUC-19, AV-3) och 500 vid saknad body (AV-2).

## Testdata och testmiljö
- **Testdatabas:** `simple_auctions_test` med kontot `auctionuser_test`, skapade med `test-database.sql` och `test-auctionuser.sql` i `simple-auctions.Tests/TestDatabase/`. Anslutningen läses från miljövariabeln `SIMPLE_AUCTIONS_TEST_CONNECTION_STRING`. Testerna stoppar om databasen eller kontot har ett annat namn.
- **Hur testdata återställs:** `ResetAsync` i TestDatabase tömmer bids, auctions och users före varje integrationstest. Testerna skapar sin egen data med `CreateUserAsync`, `CreateAuctionAsync` och `CreateBidAsync`. Testklasserna körs en i taget, eftersom de delar databas.
- **Tider:** testerna använder sluttider räknade från nu i stället för fasta datum (efter 7-dagarsregeln och datum som passerats).
- **CI:** varje jobb får en ny MySQL-container som slängs efter körningen (`docs/pipeline.md`).

## Resultat
- CI kör säkerhetskontrollerna (Dependency Check, Secret Scan och SAST) och alla tre testnivåerna på varje PR mot `dev`. Alla sex checkar måste vara gröna innan merge.
- Resultaten sparas som artefakter (TRX och JUnit XML) på varje körning, se `docs/pipeline.md`.
- Resultat per testfall står i testmanus.
- Sammanfattning 2026-12-16 (koden på `dev` efter PR #87): 154 enhetstester, 76 integrationstester och 12 Postman-samlingar med 230 kontroller (assertions). Alla gröna.
- Täckningsgrad (line coverage) mäts sedan PR #87 och visas i testrapporten på varje körning: 34,3 % för enhetstesterna och 85,3 % för integrationstesterna. Enhetstesterna ger lägre siffra eftersom repositories och `Program.cs` testas av integrationstesterna. Täckningen är bara en rapport och stoppar inte bygget. API-testerna mäts inte, eftersom API:et körs som en egen process.

## Avvikelser
Se `docs/avvikelser.md`.

## Kvarvarande begränsningar
Se `docs/begransningar-och-risker.md`.
