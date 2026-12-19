# Arbetsfördelning och individuella bidrag

Varje persons bidrag kan följas i repot via PR:erna nedan. GitHub-namnet står inom parentes. Ansvarsområdena för nya funktioner fördelades i gruppen 2026-12-08.

## Emelianna (emelianna)

**Ansvarsområde:** användare, Mina sidor (mina auktioner och auktioner jag budat på) och deploy-inställningar.

- **Utveckling:** valideringen vid registrering i `Rules/UserRules.cs`. Lösenord minst 8 tecken med TDD. GET /api/auctions/my-bids och GET /api/auctions/my-auctions med TDD, med antal bud, högsta bud och status. Tabellerna i molndatabasen och anslutningen till den i Render. Rättade samtidiga bud med TDD: transaktion med radlås på auktionen (PR #79).
- **Testning:** manuell testning av POST och GET /api/users (TM-USER-01–23). Enhetstester med NSubstitute, integrationstester mot testdatabasen och Postman-tester för användare och Mina sidor. Avsiktlig feländring FÄ-1. Integrationstester för samtidiga bud och samtidiga köp nu (TM-BID-24 och 25).
- **Dokumentation och samordning:** testmanus för USER, MYBID och MYAUC. Satte upp gruppens Trello-tavla och loggade gruppens beslut. Administrerar repot och branch protection på dev (sex obligatoriska checkar).
- **PR:er:** #4, #7, #8, #12, #17, #21, #25, #27, #38, #40, #52, #74, #79. Granskade och mergade #3, #6, #15, #19, #20, #30, #39, #41, #42, #49, #53, #54, #69, #70 och #87.

## Aythami (Ayaneda)

**Ansvarsområde:** Köp nu och databasändringar.

- **Utveckling:** integrationstestprojektet och `TestDatabase`. Ny databasstruktur med plattformar, status, Köp nu-pris, startpris och admin. GET /api/platforms. Köp nu-reglerna och Köp nu i `BidRepository.Create`, med transaktion. Köp nu-pris när en auktion skapas och vinnaren direkt efter Köp nu. Valfri beskrivning på auktioner. Admin-konto via SQL-skript.
- **Testning:** manuell testning och Postman för GET /api/auctions/{id} och DELETE /api/auth/login. Enhetstester, integrationstester och Postman för Köp nu, plattformar och beskrivning, och Postman-tester för regler som saknades över HTTP (inloggning, användare, bud, auktioner och admin, PR #91).
- **Dokumentation:** testmanus för AUC (GET /api/auctions/{id}), AUTH (DELETE), PLATFORM och Köp nu. Risk 2 och 3.
- **PR:er:** #10, #11, #14, #24, #31, #33, #35, #44, #50, #57, #69, #70, #71, #75, #77, #82, #84, #86, #89, #91.

## Daniel (WatermelonQuokka)

**Ansvarsområde:** CI/CD och buggen 500 i stället för 400.

- **Utveckling:** testprojektet, solution-filen och repository-interface för NSubstitute. Inloggningens validering i `Rules/LoginRules.cs`. Den gemensamma miljön för integrationstester (`ApiFactory`, `DatabaseTestBase`). Rättade buggen 500 i stället för 400 test-först. Dockerfile och automatisk deploy till Render vid push till main.
- **CI/CD:** workflowet i GitHub Actions med enhets-, integrations- och API-tester, testresultat som artefakter, dependency gate, sökning efter hemligheter (gitleaks) och SAST med CodeQL.
- **Testning:** manuell testning, enhetstester, integrationstester och Postman för inloggningen (TM-AUTH-01–18). Integrationstest mot SQL-injektion (TM-AUTH-23).
- **Dokumentation:** testmanus för AUTH (POST och GET), AV-1–3 och Risk 4 och 5.
- **PR:er:** #1, #2, #6, #9, #15, #20, #22, #23, #29, #30, #34, #37, #42, #45, #48, #55, #58, #59, #60, #62, #63, #65, #68, #78, #80, #81, #85, #87, #88

## Aldo (Aldo651A)

**Ansvarsområde:** listan över auktioner (status, sortering och filtrering) och 7-dagarsregeln.

- **Utveckling:** bröt ut GetAllAuctionsAsync och CreateAuctionAsync i AuctionEndpoints.cs för testbarhet, beteendet oförändrat (PR #36). Rättade TM-AUC-19 test-först: UtcDateTimeOffsetConverter läser en tid utan tidszon som UTC och godkänner bara ISO 8601 (PR #47). Byggde regeln om max 7 dagar i POST /api/auctions test-först (PR #54). Byggde sortering på sluttid och pris (PR #56) samt filtrering på status och plattform (PR #64) i GET /api/auctions. Byggde startpris i POST /api/auctions test-först: minst 1 kr, högst två decimaler och en övre gräns (PR #73)
- **Testning:** manuell testning i Postman av POST /api/auctions (TM-AUC-09–29, första körningen: 16 PASS, 1 OBSERVATION, 4 FAIL) och GET /api/auctions (TM-AUC-30–38), med kontroll i databasen via DataGrip. Hittade att fel datatyp och trasig JSON gav 500 i stället för 400 (TM-AUC-20, 23, 24, 28, rättat av Daniel i PR #42). Automatiserade Postman-tester i create-auction (TM-AUC-09–29) och list-auctions (TM-AUC-30–34, 36–38). Enhetstester för TM-AUC-09–17, 21, 22, 30, 35, 39 och 40, samt för UtcDateTimeOffsetConverter (TM-AUC-19, 20). Integrationstester för TM-AUC-10, 19 och 33. Avsiktlig feländring: ORDER BY id DESC gjorde TM-AUC-33 och 36 röda. Manuell testning av TM-AUC-41–47 med facit från databasen. Postman-tester för TM-AUC-41–43 och 46. Integrationstester för TM-AUC-41–47. Översatte auktionstesterna till engelska och hittade då att TM-AUC-16 kontrollerade fel namnlängd, vilket rättades (PR #67). Unit tester för TM-AUC-54–57, 60 och 61, integrationstester för TM-AUC-58 och 59 och Postman-tester för TM-AUC-56 och 58. Byggde och körde Docker-containern lokalt vid granskningen av PR #68. Noterade vid testningen att status och plattform inte visades i svaret (TM-AUC-34 och 46), vilket byggdes av Aythami i PR #82
- **Dokumentation:** [TEST]-, [BESLUT]- och [BUGG]-kommentarer på korten POST och GET /api/auctions, bland annat en sammanfattning med frågor till gruppen. Testmanus för TM-AUC-09–47 och 54–61 (del 7 och 8)
- **PR:er:** #18 Postman GET /api/auctions, #19 Postman POST /api/auctions, #36 enhetstester, #47 tid utan tidszon som UTC, #49 integrationstester och #54 max 7 dagar (alla mergade). #56 sortering och #64 filtrering (mergade), #67 översättning av tester (mergad), #73 startpris (mergad). Granskade och mergade #22 (Daniel) samt #24, #33 och #35 (Aythami). Granskade och mergade #50 (Aythami) och #65 (Daniel). Granskade och mergade #68 (Daniel), #74 (Emelianna), #75 och #77 (Aythami), #76 (Danial) samt #78 (Daniel). Granskade och mergade #82 och #84 (Aythami), med unit tester och integrationstester körda lokalt. Vid granskningen av #82 noterades att GetBySeller hämtade två kolumner som inte användes, vilket rättades i #84. Granskade och mergade också #86 (Aythami), där plattform, beskrivning och Köp nu visas i Mina auktioner. Granskade och mergade #91 (Aythami). #90 dokumentation (README och docs).

## Danial (Danialkarizi)

**Ansvarsområde:** budregler och admin: avbryt auktion.

- **Utveckling:** POST /api/auctions/{id}/bids med budreglerna i `Rules/BidRules.cs`, byggda test-först: belopp större än 0, minst 5 % över högsta budet, inga bud efter sluttiden, Köp nu undantas från 5 %-regeln och första budet minst startpriset. Admin kan avbryta en pågående auktion med POST /api/auctions/{id}/cancel (status Cancelled, buden finns kvar).
- **Testning:** manuell testning och Postman för GET och POST bud (TM-BID-01–14, 23) och admin avbryt (TM-ADM-01–08). Hittade manuellt att bud efter sluttiden och första bud under startpriset gav 201. TDD med gränsvärden, enhetstester med NSubstitute och integrationstester mot testdatabasen. Flyttade budens integrationstester till IntegrationTests. Avsiktliga feländringar FÄ-2 och FÄ-3.
- **Dokumentation:** testmanus för BID och kommentarer på korten för bud och admin. Granskade #79 (samtidiga bud): påpekade att TM-BID-25 saknades i koden, testet lades till innan jag godkände.
- **PR:er:** #3, #13, #16, #26, #28, #32, #39, #41, #43, #46, #51, #53, #66, #72, #76. Granskade och godkände #8, #12, #17, #21, #25, #27, #40 och #79 (Emelianna), #23, #37, #45, #48, #55, #58, #59, #63, #80, #81 och #88 (Daniel), #31 och #71 (Aythami) samt #36 (Aldo).
