# Avvikelser

Fel som hittats i testerna. För varje avvikelse står var den hittades, orsaken (kod, test, testdata eller miljö), åtgärden, regressionstestet och status. Sist står kontrollerna med avsiktlig feländring.

---

### AV-1: Inloggning godkände lösenord med bara mellanslag (401 i stället för 400)
- **Hittad i test:** TM-AUTH-06 (manuellt i Postman, 2026-11-28)
- **Orsak:** kod. Inloggningen kontrollerade lösenordet med `string.IsNullOrEmpty`, registreringen med `string.IsNullOrWhiteSpace`. Samma indata bedömdes alltså olika, och ett lösenord med bara mellanslag gick vidare till databasen och gav 401. Kravet: ogiltig indata ska ge 400, samma bedömning som vid registrering (TM-USER-06).
- **Åtgärd:** test först. Lösenordet kontrolleras med `IsNullOrWhiteSpace` i Rules/LoginRules.cs (commit 2f38cf4, 2026-11-29).
- **Regressionstest:** xUnit `TM_AUTH_06_WhiteSpacePassword_ReturnsError` (LoginRules, rött före rättningen och grönt efter) och `EmptyOrWhiteSpaceInput_ReturnsBadRequest`, rad TM-AUTH-06 (endpoint).
- **Status:** åtgärdad. Omkörd manuellt med PASS 2026-11-29 och 2026-12-01. Buggkort: "BUGG: Inloggning godkänner lösenord med bara mellanslag (401 i stället för 400)".
- **Vem:** Daniel

### AV-2: Saknad eller trasig request body gav 500 i stället för 400
- **Hittad i test:** TM-AUTH-10 (POST /api/auth/login utan body, 2026-11-28) samt TM-AUC-20, 23, 24 och 28 (POST /api/auctions med fel datatyp, null och trasig JSON, Aldo) och TM-BID-12 (bud med text i stället för siffra, 2026-11-29, Danial). Bekräftad i CI med Newman 2026-12-09.
- **Orsak:** kod. Modellbindningen kastar `BadHttpRequestException` (ett klientfel), men `UseExceptionHandler()` i Program.cs gjorde om den till 500. Felet fanns bara i miljön Development, eftersom `ThrowOnBadRequest` bara är på där. Därför hittade integrationstesterna (miljön Testing) aldrig felet, medan Postman och Newman (Development) gjorde det. Kravet: klientens fel ska ge 400, inte ett serverfel.
- **Åtgärd:** test först i PR #42 (mergad 2026-12-10). Integrationstestet kördes i Development och var rött med 500 (commit 40975b7). Rättning: `StatusCodeSelector` på `UseExceptionHandler` i Program.cs, så att `BadHttpRequestException` får sin egen statuskod (400) i alla miljöer, medan andra fel fortfarande ger 500 (commit 4f62868).
- **Regressionstest:** integrationstest `TM_AUTH_10_MissingBody_ReturnsBadRequest` (API:et i Development). Postman/Newman: TM-AUTH-10 och TM-AUC-20, 23, 24, 28, alla gröna i CI 2026-12-10. TM-BID-12 kördes om manuellt 2026-12-15 och gav 400.
- **Status:** åtgärdad. Buggkort: "BUGG: Anrop utan body ger 500 i stället för 400" och "BUGG: Felaktig JSON i POST /api/auctions ger 500 i stället för 400".
- **Vem:** Daniel (rättning), Aldo (TM-AUC-fallen)

### AV-3: Sluttid utan tidszon tolkas efter serverns tidszon
- **Hittad i test:** TM-AUC-19 (Newman i CI, 2026-12-09). Grönt lokalt men rött i CI: `expected '2030-01-01T12:00:00+00:00' to deeply equal '2030-01-01T11:00:00+00:00'`.
- **Orsak:** miljö, som visar ett beteende i koden. En `endTime` utan `Z` eller offset binds till `DateTimeOffset` med serverns lokala tidszon: svensk tid lokalt (+01:00), UTC på GitHubs server. Samma anrop ger alltså olika sluttid beroende på dator. Testet förväntade sig svensk tid, så det fungerade bara lokalt. README:n säger "Skicka `endTime` som ISO 8601 med `Z` eller explicit offset".
- **Beslut:** gruppen valde 2026-12-11 alternativ 2: en tid utan tidszon tolkas som UTC. Alternativ 1 (en tid utan tidszon ger 400) valdes bort och tas upp som möjlig förbättring. Beslutet står på kortet "❓ TM-AUC-19 failar i CI – tidszonen beror på servern" och på kortet "❓ Beslut att ta i gruppen".
- **Åtgärd:** PR #47 (Aldo, mergad 2026-12-11). Ny `UtcDateTimeOffsetConverter` (registrerad i Program.cs) läser en tid utan tidszon som UTC, oberoende av serverns tidszon. Tider med `Z` eller offset fungerar som förut, och format som inte är ISO 8601 nekas (efter Daniels granskning, så att till exempel "01/02/2030" inte tolkas som 2 januari).
- **Regressionstest:** enhetstester `TM_AUC_19_Read_TimeWithoutTimezone_IsTreatedAsUtc`, `Read_IsoFormatWithTimezone_ReturnsCorrectUtcTime` och `Read_NonIsoFormat_ThrowsJsonException` (UtcDateTimeOffsetConverterTests), integrationstest `TM_AUC_19_PostAuction_EndTimeWithoutTimezone_IsTreatedAsUtc` och TM-AUC-19 i Postman/Newman (förväntar 12:00 UTC). Gröna i CI.
- **Status:** åtgärdad
- **Vem:** Daniel (hittad och analyserad), Aldo (rättning)

### AV-4: Två bud samtidigt kunde båda sparas, och två köp nu samtidigt gav 500
- **Hittad i test:** TM-BID-24 och TM-BID-25 (integrationstester, 2026-12-16). Risken togs först upp av Daniel i granskningen av PR #16 och stod som Risk 6. Lokalt mot API och databas sparades båda buden i 29 av 30 försök när två bud skickades samtidigt.
- **Orsak:** kod. `BidRepository.Create` läste auktionen och högsta budet innan transaktionen startade, utan lås. Två bud hann då läsa samma högsta bud och båda klarade 5 %-regeln. Vid två köp nu samtidigt sparades bara ett bud, men MySQL avbröt det andra med "Deadlock found when trying to get lock", vilket blev 500 i API:t.
- **Åtgärd:** test först. Transaktionen startar nu innan något läses, auktionen läses med `SELECT ... FOR UPDATE` och högsta budet läses i samma transaktion. Ett andra bud på samma auktion väntar tills det första är sparat (PR #79, mergad 2026-12-16).
- **Regressionstest:** xUnit-integrationstester `TM_BID_24_Create_TwoBidsAtTheSameTime_OnlyOneIsSaved` (rött 6 av 6 före rättningen, committat rött) och `TM_BID_25_Create_TwoBuyNowBidsAtTheSameTime_OnlyOneIsSaved` (rött 3 av 3 före rättningen). Båda körs i 10 omgångar med `Task.WhenAll`. Gröna i CI.
- **Status:** åtgärdad
- **Vem:** Daniel (risken i granskning), Emelianna (test och rättning)

### AV-5: Regeln om befintliga bud vid Köp nu stämde inte med koden
- **Hittad i:** genomgång av reglerna mot koden (december 2026)
- **Orsak:** dokumentation. Regeln sa att befintliga bud dras tillbaka när någon köper nu, men i koden ligger buden kvar i budhistoriken.
- **Beslut:** gruppen 2026-12-16. Koden behålls. Buden ligger kvar men kan inte vinna, eftersom Köp nu-budet blir högsta bud och auktionen får status Sold.
- **Åtgärd:** regeltexten ändrad i `docs/krav-och-regler.md`. Ingen ändring i koden.
- **Relaterat test:** TM-BID-15 (ett Köp nu-bud sparas och auktionen får status Sold)
- **Status:** åtgärdad

---

## Kontroll med avsiktlig feländring
En avsiktlig feländring visar att ett relevant test upptäcker felet. Ändringen görs tillfälligt, testerna körs och ändringen tas bort igen.

### FÄ-1: Lösenordsgränsen sänkt från 8 till 7 tecken
- **Datum:** 2026-12-11
- **Ändring:** i Rules/UserRules.cs ändrades `password.Length < 8` tillfälligt till `password.Length < 7`. Ett lösenord på 7 tecken släpps då igenom, fast kravet är minst 8.
- **Körning:** alla enhetstester (simple-auctions.Tests).
- **Upptäcktes av:** TM-USER-22 (7 tecken ska nekas), raden i `Validate_InvalidInput_ReturnsError` i UserRulesTests. Testet blev rött.
- **Slutsats:** gränsvärdestestet precis under gränsen fångar ett fel i jämförelsen, där sådana fel oftast hamnar. Ett test med bara 1 tecken (TM-USER-08) hade inte märkt det.
- **Återställt:** ja, ändringen togs bort och alla enhetstester var gröna igen. Inget committades.
- **Vem:** Emelianna

### FÄ-2: Sorteringen av bud vänd (DESC till ASC)
- **Ändring:** i SQL-frågan för bud ändrades `DESC` till `ASC`, så att lägsta budet kom först.
- **Upptäcktes av:** TM-BID-02 (buden ska visas med högsta budet först). Testet blev rött.
- **Återställt:** ja
- **Källa:** testmanus del 5 (TM-BID-02) och Danials del av docs/arbetsfordelning.md
- **Vem:** Danial

### FÄ-3: NotFound ändrat till Ok i POST bud
- **Datum:** 2026-12-04
- **Ändring:** i endpointen för att lägga bud ändrades svaret `NotFound` till `Ok`.
- **Upptäcktes av:** bara TM-BID-10 (bud på auktion som inte finns ska ge 404) blev rött.
- **Återställt:** ja
- **Källa:** Danials [TEST]-kommentar (xUnit) på kortet POST /api/auctions/{id}/bids
- **Vem:** Danial

### FÄ-4: Sorteringen av auktionslistan ändrad (ORDER BY id DESC)
- **Ändring:** `ORDER BY id DESC` i SQL-frågan för listan över auktioner.
- **Upptäcktes av:** TM-AUC-33 och TM-AUC-36 blev röda.
- **Källa:** Aldos arbetsfördelning (kommentar på kortet docs/arbetsfordelning.md, 2026-12-12)
- **Vem:** Aldo
