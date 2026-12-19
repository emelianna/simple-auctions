# Krav och auktionsregler

Reglerna beslutades av gruppen innan de byggdes, de första 2026-11-23.

Senast uppdaterad 2026-12-16 (samtidiga anrop, PR #79). Före det 2026-12-15 (admin avbryter, PR #66, och budreglerna i PR #71), 2026-12-14 (startpris minst 1 krona) och 2026-12-12 (minsta höjning 5 % och sluttid högst 7 dagar).

## Auktionstyp

**Engelsk auktion (stigande) kombinerad med Köp nu.** Budgivarna höjer öppet, och högsta giltiga bud vinner när tiden går ut. En auktion kan också avslutas direkt när någon accepterar ett fast köp nu-pris.

## Vad auktionerna säljer

**Spel.**

## Språk

Kodkommentarer och utskrifter (API-svar och felmeddelanden) skrivs på **engelska**.

## Budregler

- Ett bud som är lika med eller lägre än nuvarande högsta bud **nekas med ett felmeddelande**.
- **Minsta höjning är 5 %.** Ett nytt bud måste vara minst 5 % högre än nuvarande högsta bud, annars nekas det. Undantag: ett köp nu-bud godkänns även om det är mindre än 5 % över högsta budet (beslut 2026-12-11, TM-BID-22, PR #51).
- Bud är **bindande**. Ett lagt bud kan inte ångras.
- **Startpriset är minst 1 krona** (beslut i gruppen 2026-12-14). I databasen är `start_amount` som standard 1 och får inte vara lägre än 1 (PR #50).
- Bud måste komma innan sluttiden nåtts.
- Säljaren kan inte buda på sin egen auktion, och bara en pågående auktion (status Ongoing) tar emot bud (PR #71).

## Köp nu

- Köp nu gäller hela auktionen.
- Befintliga bud ligger kvar i budhistoriken när någon köper nu, men kan inte vinna. Köp nu-budet blir högsta bud (beslut 2026-12-16, se AV-5 i `docs/avvikelser.md`).
- Ett köp nu-bud sparas till köp nu-priset, och auktionen får status Sold (PR #71).

## Tid

- **En auktions sluttid får ligga högst 7 dagar fram i tiden.** Om sluttiden ligger längre fram svarar POST /api/auctions 400 med meddelandet "endTime can be at most 7 days from now." Exakt 7 dagar godkänns (TM-AUC-39 och TM-AUC-40, PR #54).
- Sluttiden måste ligga i framtiden.
- En sluttid utan tidszon tolkas som UTC (beslut 2026-12-11, TM-AUC-19, PR #47).

## Auktion utan bud

- När en auktion avslutas **utan bud** tas annonsen bort, det vill säga den markeras som **ej aktiv**. I databasen sätter en schemalagd händelse (`update_to_sold`, varje minut) status Ended på en auktion utan bud när sluttiden passerats, och Sold om den har bud.

## Data

- **Ingen data raderas**, den uppdateras i stället (till exempel en status). Gäller även avbrutna och avslutade auktioner.

## Gränsfall

- Lika bud: nekas (se Budregler).
- Inga bud: annonsen blir ej aktiv.
- Ett enda bud: det vinner auktionen (beslut 2026-12-16).
- Samtidiga anrop: om två bud kommer samtidigt på samma auktion sparas bara ett. Det andra budet väntar tills det första är sparat och prövas sedan mot det nya högsta budet, så två bud på samma belopp ger att det andra nekas av 5 %-regeln. Två köp nu samtidigt ger ett köp, och den andra köparen får "Auction is not ongoing." (PR #79, TM-BID-24 och TM-BID-25)
- Tidsgränser: sluttiden får ligga högst 7 dagar fram (se Tid).

## Behörigheter

- **Alla inloggade användare** får skapa auktioner. Den som skapar en auktion blir dess säljare. Ingen särskild säljarroll (beslut 2026-12-09).
- En **säljare kan inte avsluta** sin egen auktion i förtid (beslut 2026-12-09).
- **Admin kan avsluta** en auktion (beslut 2026-12-09). Uppgiften föreslår att avbryta en auktion som admin-funktion. Byggt i PR #66: POST /api/auctions/{id}/cancel sätter status Cancelled, och buden finns kvar. Den som inte är admin får 403.

## Funktioner som API:et ska ha

Listan kommer från uppgiften. Status kontrollerad mot dev 2026-12-16.

| Funktion | Endpoint | Status |
|---|---|---|
| Registrera användare | POST /api/users | finns |
| Logga in och logga ut | POST, GET och DELETE /api/auth/login | finns |
| Lista aktiva auktioner med sortering | GET /api/auctions?sort=endTime eller price | finns |
| Filtrera på kategori och status | GET /api/auctions?platformId=...&status=... | finns |
| Visa en auktion med budhistorik | GET /api/auctions/{id} | finns |
| Skapa auktion med beskrivning, startpris och sluttid | POST /api/auctions | finns |
| Mina auktioner | GET /api/auctions/my-auctions | finns |
| Lägga bud som inloggad | POST /api/auctions/{id}/bids | finns |
| Status och vinnare | GET /api/auctions/{id} (status, ended, winnerId) | finns |
| Auktioner jag har budat på | GET /api/auctions/my-bids | finns |
| En admin-funktion | POST /api/auctions/{id}/cancel | finns |
