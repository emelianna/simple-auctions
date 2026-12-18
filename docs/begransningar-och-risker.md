# Kända begränsningar och kvarvarande risker

Senast uppdaterad 2026-12-16.

## Kända begränsningar

- Alla valideringsfel vid registrering ger samma generella meddelande ("A valid email and password (8–128 characters) are required."). Användaren får inte veta om det är e-posten eller lösenordet som är fel. Hittat i TM-USER-03 till 07.
- GET /api/auctions/{id} returnerar 404 Not Found utan felmeddelande även när id har ogiltigt format eller ogiltigt värde (till exempel "abc", 0 eller -1), eftersom endpointen använder route constraint `{id:int}` och saknar separat indatavalidering (400). Hittat i TM-AUC-05 till 07.
- Kontrollen efter deploy gör bara ett anrop (GET /api/auctions måste ge 200). Den visar att tjänsten startar och når molndatabasen, men testar inte inloggning, bud eller andra regler i den driftsatta versionen.
- Testerna i CI körs på Debug-bygget, medan Dockerfilen publicerar Release. Det som driftsätts är alltså inte exakt det som testats (se `docs/pipeline.md`).

## Kvarvarande risker

### Risk 1: Lösenord kräver bara 8 tecken

- **Status:** delvis åtgärdad. Tidigare godkändes allt mellan 1 och 128 tecken, till exempel "a". Sedan 2026-12-09 krävs minst 8 tecken (PR #27).
- **Sannolikhet:** medel (lösenord med 8 tecken och vanliga lösenord som "12345678" godkänns fortfarande)
- **Konsekvens:** korta eller vanliga lösenord är lättare att knäcka genom gissning (brute force)
- **Varför den finns kvar:** gruppen valde 8 tecken, eftersom gruppens testlösenord har 8 tecken och inga andra tester påverkas. NIST rekommenderar minst 15 tecken när lösenordet är enda inloggningsfaktorn.
- **Möjlig åtgärd:** höja gränsen till 15 tecken och kontrollera lösenordet mot en lista över vanliga lösenord, byggt med TDD
- **Hittad i:** TM-USER-08 (2026-11-24). Gränsen testas med TM-USER-22 (7 tecken ger 400) och TM-USER-23 (8 tecken godkänns).

### Risk 2: Publik exponering av användar-ID:n och fullständig budhistorik utan inloggning

- **Sannolikhet:** medel (GET /api/auctions/{id} är helt öppen utan inloggning)
- **Konsekvens:** vem som helst kan se kopplingen mellan `sellerId`, `buyerId`, `winnerId` samt alla budbelopp och tidsstämplar, vilket kan användas för att kartlägga användare
- **Varför den finns kvar:** enligt specifikation och avgränsning i README.md ska auktioner och öppna bud kunna visas utan inloggning
- **Möjlig åtgärd:** i en produktionslösning bör man överväga anonymiserade visningsnamn i stället för interna användar-ID:n, eller kräva inloggning för fullständig budhistorik
- **Hittad i:** TM-AUC-01 till 03 (2026-11-27)

### Risk 3: Kantfallet exakt på sluttiden testas bara i regeln, inte i hela kedjan

- **Sannolikhet:** låg (kräver ett anrop i exakt samma ögonblick som sluttiden)
- **Konsekvens:** regeln `now >= endTime` gör att ett bud exakt på sluttiden nekas. Regeln är testad exakt på gränsen, men om koden runt regeln skickar in fel tid (till exempel lokal tid i stället för UTC) fångas det inte av något test exakt på sluttiden.
- **Vad som är testat:** enhetstesterna för TM-BID-14 i BidRulesTests.cs testar regeln en sekund före, exakt på och efter sluttiden. Det går eftersom regeln tar tiden som parameter. Avslutad auktion utan bud (TM-AUC-08) är också verifierad i Postman och xUnit (2026-12-01).
- **Varför den finns kvar:** BidRepository.cs och AuctionEndpoints.cs läser klockan direkt med `DateTimeOffset.UtcNow`. Därför kan inget integrations- eller API-test styra klockan så att anropet hamnar exakt på sluttiden.
- **Möjlig åtgärd:** registrera TimeProvider i Program.cs och använda den i stället för `DateTimeOffset.UtcNow`. Då kan testerna använda en fejkad klocka (FakeTimeProvider) och testa hela kedjan exakt på sluttiden.
- **Hittad i:** TM-AUC-01 till 03 (uppdaterad 2026-12-16 efter kontroll av enhetstesterna för TM-BID-14)

### Risk 4: Svarstiden kan avslöja vilka e-postadresser som är registrerade

- **Sannolikhet:** låg (kräver många anrop och noggrann tidsmätning; svaret i sig är identiskt, 401 med tom body)
- **Konsekvens:** en angripare skulle i teorin kunna ta reda på vilka e-postadresser som finns, eftersom inloggning med okänd e-post svarar snabbare än med fel lösenord (lösenordet hashas bara när användaren finns)
- **Varför den finns kvar:** diskuterat med lärare 2026-11-30; går att åtgärda men bedöms inte värt att prioritera i projektet
- **Möjlig åtgärd:** kör alltid lösenordskontrollen, mot en fast dummy-hash när användaren saknas, så att båda fallen tar lika lång tid
- **Hittad i:** kodgranskning av POST /api/auth/login i samband med TM-AUTH-02 och 03 (2026-11-28); beteendet visas i enhetstestet för TM-AUTH-03

### Risk 5: SAST (CodeQL) ser inte användarens indata i våra endpoints

- **Status:** ingen sårbarhet i koden i dag. Alla SQL-frågor använder `@`-parametrar. Den enda frågan som byggs med text, `ORDER BY` i `AuctionRepository`, väljer mellan tre fasta värden i en `switch`, så användarens värde hamnar aldrig i SQL:en (kontrollerat 2026-12-13). Åtgärd 1 nedan är byggd (PR #63, mergad 2026-12-13).
- **Sannolikhet:** låg (kräver att någon senare bygger SQL med användarens indata, till exempel med `+` eller `$"..."`, och att det inte upptäcks i granskningen av PR:en)
- **Konsekvens:** hög. SQL-injektion kan till exempel kringgå inloggningen eller läsa och ändra data i databasen, och SAST-jobbet i CI skulle ändå vara grönt.
- **Varför den finns kvar:** CodeQL följer inte indata från endpoints som registreras som metoder, till exempel `group.MapPost("", LoginUserAsync)`, och så är alla våra endpoints skrivna. Bevisat i PR #62 med en tillfällig SQL-injektion i `UserRepository.GetByEmail`: via inloggningen hittades den inte (varken med `build-mode: none` eller `manual`), men via en tillfällig endpoint skriven som lambda hittades den direkt (`high cs/sql-injection`), både med `string` och med `LoginDto`. Felet ligger alltså i hur endpointen registreras, inte i DTO:erna eller i gaten.
- **Möjlig åtgärd:** (1) ✅ byggt i PR #63 (TM-AUTH-23, på dev): ett integrationstest som loggar in med e-posten `' OR '1'='1` och förväntar 401, så att en framtida SQL-injektion i inloggningen fångas av testerna och CI blir rött; (2) punkt i granskningen av PR:er: SQL bara med `@`-parametrar; (3) en egen CodeQL-modell som markerar parametrarna i våra endpoint-metoder som indata (mer avancerat).
- **Hittad i:** PR #62, SAST-jobbet i CI (2026-12-13)

## Åtgärdade risker

Risker som fanns under projektet men är åtgärdade. De står kvar här så att det syns vad som gjordes.

### Risk 6: Två bud samtidigt kunde båda godkännas (åtgärdad)

- **Status:** åtgärdad i PR #79 (mergad 2026-12-16)
- **Vad problemet var:** två bud på samma auktion kunde sparas fast bara ett av dem borde ha godkänts, till exempel två bud på samma belopp. Lokalt sparades båda buden i 29 av 30 försök när de skickades samtidigt.
- **Varför det hände:** `BidRepository.Create` läste högsta budet och kontrollerade reglerna innan transaktionen startade, och auktionens rad låstes inte. Daniel tog upp risken i granskningen av PR #16. Gruppen skrev den först som känd risk.
- **Åtgärd:** transaktionen startar nu först, auktionen läses med `SELECT ... FOR UPDATE` och det högsta budet läses i samma transaktion. Ett andra bud på samma auktion väntar tills det första är sparat.
- **Fynd under arbetet:** två Köp nu-bud samtidigt sparade redan bara ett bud, men det andra anropet fick ett deadlock-fel från MySQL och blev 500 i API:t. Rättningen löser det också. Nu får den andra köparen "Auction is not ongoing."
- **Tester:** TM-BID-24 (två vanliga bud samtidigt) och TM-BID-25 (två Köp nu samtidigt), integrationstester med `Task.WhenAll` i 10 omgångar. TM-BID-24 committades rött före rättningen.
- **Kvar att tänka på:** låset gör att bud på samma auktion får vänta på varandra (några millisekunder lokalt). Bud på olika auktioner påverkas inte. Belastning är inte testad.
- **Hittad i:** granskningen av PR #16 (Daniel), mätt och åtgärdad 2026-12-16
