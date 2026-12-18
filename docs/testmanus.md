# Manuella testmanus och resultat

Testfallen är valda med ekvivalensklasser och gränsvärden. Varje testmanus har förutsättningar, testdata, steg, förväntat och faktiskt resultat, och anger om testfallet är automatiserat (xUnit-enhetstest, integrationstest eller Postman/Newman). Test-ID:t (till exempel TM-USER-08) är detsamma i testmanuset, i testnamnet i koden och i Postman, så att man kan följa ett testfall från manuell utforskning till automatiserat test.

- **Ekvivalensklass:** möjliga värden delas in i grupper som borde bete sig likadant, och ett värde ur varje grupp testas.
- **Gränsvärde:** värden precis vid gränsen testas, till exempel 7 och 8 tecken när lösenordet kräver minst 8.

Fel som testerna hittat står i [avvikelser.md](avvikelser.md).

## Innehåll
- Del 1: USER (POST och GET /api/users)
- Del 2: AUTH (POST och DELETE /api/auth/login)
- Del 3: AUC (GET /api/auctions/{id})
- Del 4: AUTH (GET /api/auth/login)
- Del 4: Mina sidor (MYBID och MYAUC)
- Del 5: BID (GET och POST /api/auctions/{id}/bids)
- Del 6: PLATFORM
- Del 7: AUC (POST /api/auctions)
- Del 8: AUC (GET /api/auctions)
- Del 9: Köp nu och beskrivning
- Del 10: ADM (POST /api/auctions/{id}/cancel)

## Mall

Varje testfall får ett eget block under rätt område. Kopiera mallen.

### TM-AREA-nr: _kort namn på testfallet_

- **Teknik:** (till exempel ekvivalensklass, gränsvärde)
- **Förutsättningar:**
- **Steg:**
- **Testdata:**
- **Förväntat:**
- **Faktiskt:**
- **Resultat:** PASS / FAIL
- **Automatiserat som:** (testnamn i xUnit/Postman, eller "nej")

---

---

# Del 1: USER (POST och GET /api/users)

## USER (POST /api/users)

**Status:** manuell utforskning klar 2026-11-24. 15 testfall, alla PASS. TM-USER-22 och 23 tillkom 2026-12-09.

Kända gränser i koden (UserEndpoints.cs): e-post högst 254 tecken, lösenord 8–128 tecken (inte bara mellanslag). E-posten trimmas och görs om till små bokstäver. Alla 400-fel ger samma meddelande: "A valid email and password (8–128 characters) are required."

**Ändrat 2026-12-09 (PR #27):** lägsta lösenordslängd höjdes från 1 till 8 tecken. Därför ändrades TM-USER-08, och TM-USER-22 och TM-USER-23 lades till.

Gemensamt för alla: **Förutsättning** API:et körs lokalt och e-posten är ny (utom TM-USER-02 och 15). **Steg** POST /api/users med JSON-body. Körda av Emelianna 2026-11-24 på feature-create-user. Automatiserade senare, se "Automatiserat som" på varje testfall.

### TM-USER-01: Giltig e-post och giltigt lösenord

- **Teknik:** ekvivalensklass (giltig indata)
- **Testdata:** [test2@example.com](mailto:test2@example.com "‌") / Hemligt123
- **Förväntat:** 201; svaret har id och email, varken lösenord eller hash
- **Faktiskt:** 201, `{ "id": 3, "email": "test2@example.com" }`
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_ValidInput_ReturnsNull`, rad TM-USER-01 (UserRulesTests). Postman, "TM-USER-01 Registrera ny användare" (`postman/users.postman_collection.json`)

### TM-USER-02: E-post som redan finns

- **Teknik:** ekvivalensklass (dubblett)
- **Förutsättning:** [test1@example.com](mailto:test1@example.com "‌") är redan registrerad
- **Testdata:** [test1@example.com](mailto:test1@example.com "‌") / Hemligt123
- **Förväntat:** 409 med tydligt felmeddelande
- **Faktiskt:** 409, "Email is already registered."
- **Resultat:** PASS
- **Automatiserat som:** integrationstest, `TM_USER_02_Create_DuplicateEmail_ThrowsDuplicateKey` (UserRepositoryTests). Postman, "TM-USER-02 Samma e-post igen ger 409" (`postman/users.postman_collection.json`)

### TM-USER-03: E-post utan \@

- **Teknik:** ekvivalensklass (ogiltig e-post)
- **Testdata:** [test3example.com](http://test3example.com "‌") / Hemligt123
- **Förväntat:** 400 med felmeddelande om ogiltig e-post
- **Faktiskt:** 400, generellt meddelande
- **Resultat:** PASS. Anmärkning: meddelandet säger inte vilket fält som är fel.
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-03 (UserRulesTests). xUnit, `CreateUser_InvalidInput_ReturnsBadRequest`, rad TM-USER-03 (UserEndpointsTests). Postman, "TM-USER-03 E-post utan @ ger 400" (`postman/users.postman_collection.json`)

### TM-USER-04: E-post utan text efter \@

- **Teknik:** ekvivalensklass (ogiltig e-post)
- **Testdata:** test4@ / Hemligt123
- **Förväntat:** 400
- **Faktiskt:** 400, generellt meddelande
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-04 (UserRulesTests)

### TM-USER-05: E-post utan text före \@

- **Teknik:** ekvivalensklass (ogiltig e-post)
- **Testdata:** \@example .com / Hemligt123
- **Förväntat:** 400
- **Faktiskt:** 400, generellt meddelande
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-05 (UserRulesTests)

### TM-USER-06: Lösenord med bara mellanslag

- **Teknik:** ekvivalensklass (endast blanktecken)
- **Testdata:** [test5@example.com](mailto:test5@example.com "‌") / "    " (4 mellanslag)
- **Förväntat:** 400
- **Faktiskt:** 400
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-06 (UserRulesTests)

### TM-USER-07: Tomt lösenord (0 tecken)

- **Teknik:** gränsvärde (tomt, långt under minimum 8)
- **Testdata:** [test6@example.com](mailto:test6@example.com "‌") / ""
- **Förväntat:** 400
- **Faktiskt:** 400
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-07 (UserRulesTests). xUnit, `CreateUser_InvalidInput_ReturnsBadRequest`, rad TM-USER-07 (UserEndpointsTests). Postman, "TM-USER-07 Tomt lösenord ger 400" (`postman/users.postman_collection.json`)

### TM-USER-08: Lösenord på 1 tecken

- **Teknik:** ekvivalensklass (för kort lösenord, under minimum 8)
- **Testdata:** [test7@example.com](mailto:test7@example.com "‌") / "a"
- **Förväntat:** 400 (före 2026-12-09: 201)
- **Faktiskt:** valideringsfel i det automatiska testet (ger 400 i API:et). Första manuella körningen, med den gamla regeln, gav 201.
- **Resultat:** PASS. Anmärkning: regeln ändrades 2026-12-09 i PR #27. Förut godkändes mycket svaga lösenord. Därför höjdes minimum till 8 tecken.
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-08 (UserRulesTests)

### TM-USER-09: E-post på 254 tecken

- **Teknik:** gränsvärde (största tillåtna)
- **Testdata:** "test8@" + 248 "n" (254 tecken) / Hemligt123
- **Förväntat:** 201
- **Faktiskt:** 201
- **Resultat:** PASS. Anmärkning: domän utan punkt och längre än en riktig domän godkänns.
- **Automatiserat som:** xUnit, `TM_USER_09_EmailAtMaxLength_ReturnsNull` (UserRulesTests)

### TM-USER-10: E-post på 255 tecken

- **Teknik:** gränsvärde (ett över största tillåtna)
- **Testdata:** "test10@" + 248 "n" (255 tecken) / Hemligt123
- **Förväntat:** 400
- **Faktiskt:** 400
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_USER_10_EmailAboveMaxLength_ReturnsError` (UserRulesTests). Postman, "TM-USER-10 E-post på 255 tecken ger 400" (`postman/users.postman_collection.json`)

### TM-USER-11: Lösenord på 128 tecken

- **Teknik:** gränsvärde (största tillåtna)
- **Testdata:** [test11@example.com](mailto:test11@example.com "‌") / "password" + 120 "x" (128 tecken)
- **Förväntat:** 201
- **Faktiskt:** 201
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_USER_11_PasswordAtMaxLength_ReturnsNull` (UserRulesTests)

### TM-USER-12: Lösenord på 129 tecken

- **Teknik:** gränsvärde (ett över största tillåtna)
- **Testdata:** [test12@example.com](mailto:test12@example.com "‌") / "password" + 121 "x" (129 tecken)
- **Förväntat:** 400
- **Faktiskt:** 400
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_USER_12_PasswordAboveMaxLength_ReturnsError` (UserRulesTests) och `TM_USER_12_PasswordAboveMaxLength_ReturnsBadRequest` (UserEndpointsTests)

### TM-USER-13: Fältet email saknas

- **Teknik:** ekvivalensklass (saknat fält)
- **Testdata:** `{ "password": "Hemligt123" }`
- **Förväntat:** 400
- **Faktiskt:** 400, generellt meddelande
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-13 (UserRulesTests). xUnit, `CreateUser_InvalidInput_ReturnsBadRequest`, rad TM-USER-13 (UserEndpointsTests). Postman, "TM-USER-13 Fältet email saknas ger 400" (`postman/users.postman_collection.json`)

### TM-USER-14: Fältet password saknas

- **Teknik:** ekvivalensklass (saknat fält)
- **Testdata:** `{ "email": "test13@example.com" }`
- **Förväntat:** 400
- **Faktiskt:** 400, generellt meddelande
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-14 (UserRulesTests). xUnit, `CreateUser_InvalidInput_ReturnsBadRequest`, rad TM-USER-14 (UserEndpointsTests)

### TM-USER-15: Befintlig e-post med stora bokstäver

- **Teknik:** ekvivalensklass (dubblett, skiftlägesokänslig)
- **Förutsättning:** [test1@example.com](mailto:test1@example.com "‌") är redan registrerad
- **Testdata:** [TEST1@example.com](mailto:TEST1@example.com "‌") / Hemligt123
- **Förväntat:** 409, eftersom e-posten görs om till små bokstäver (ToLowerInvariant)
- **Faktiskt:** 409, "Email is already registered."
- **Resultat:** PASS
- **Automatiserat som:** Postman, "TM-USER-15 Dublett med stora bokstäver" (`postman/users.postman_collection.json`)

### TM-USER-22: Lösenord på 7 tecken

- **Teknik:** gränsvärde (ett under minimum 8)
- **Testdata:** "abcdefg" (7 tecken)
- **Förväntat:** 400 (valideringsfel)
- **Faktiskt:** valideringsfel
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_InvalidInput_ReturnsError`, rad TM-USER-22 (UserRulesTests). xUnit, `CreateUser_InvalidInput_ReturnsBadRequest`, rad TM-USER-22 (UserEndpointsTests). Postman, "TM-USER-22 Lösenord på 7 tecken ger 400" (`postman/users.postman_collection.json`)

### TM-USER-23: Lösenord på 8 tecken

- **Teknik:** gränsvärde (minsta tillåtna)
- **Testdata:** "abcdefgh" (8 tecken)
- **Förväntat:** 201 (inget valideringsfel)
- **Faktiskt:** inget valideringsfel
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `Validate_ValidInput_ReturnsNull`, rad TM-USER-23 (UserRulesTests). xUnit, `TM_USER_23_PasswordAtMinLength_ReturnsCreated` (UserEndpointsTests). Postman, "TM-USER-23 Lösenord på 8 tecken ger 201" (`postman/users.postman_collection.json`)

## USER (GET /api/users/{id})

**Status:** manuell utforskning klar 2026-11-27 (Emelianna). 6 testfall, alla PASS.

Gemensamt: **Förutsättning** API:et körs lokalt. **Steg** logga in med POST /api/auth/login (Postman sparar sessionskakan), sedan GET /api/users/{id} utan body. Körda på feature-create-user.

### TM-USER-16: Inloggad användare hämtar sin egen användare

- **Teknik:** ekvivalensklass (tillåten åtkomst: inloggad, eget id)
- **Förutsättningar:** [test1@example.com](mailto:test1@example.com "‌") finns (id 1); inloggad som test1
- **Steg:** 1. POST /api/auth/login med [test1@example.com](mailto:test1@example.com "‌") / Hemligt123 (svaret visar id 1) 2. GET /api/users/1
- **Testdata:** id = 1
- **Förväntat:** 200 med den egna användarens id och email, utan lösenord eller hash
- **Faktiskt:** 200, `{ "id": 1, "email": "test1@example.com" }`
- **Resultat:** PASS
- **Automatiserat som:** Postman, "TM-USER-16 Hämta egen användare" (`postman/users.postman_collection.json`)

### TM-USER-17: Inloggad användare försöker hämta en annan användare

- **Teknik:** ekvivalensklass (nekad åtkomst: inloggad, annans id)
- **Förutsättningar:** inloggad som test1 (id 1); [test2@example.com](mailto:test2@example.com "‌") finns (id 3)
- **Steg:** 1. POST /api/auth/login med [test1@example.com](mailto:test1@example.com "‌") / Hemligt123 2. GET /api/users/3
- **Testdata:** id = 3
- **Förväntat:** felmeddelande; ingen information om användare 3 visas
- **Faktiskt:** 403 Forbidden
- **Resultat:** PASS
- **Automatiserat som:** Postman, "TM-USER-17, försöka hämta någon annans användare" (`postman/users.postman_collection.json`)

### TM-USER-18: Utloggad användare försöker hämta en användare

- **Teknik:** ekvivalensklass (nekad åtkomst: ej inloggad)
- **Förutsättningar:** [test1@example.com](mailto:test1@example.com "‌") finns (id 1); utloggad
- **Steg:** 1. DELETE /api/auth/login (logga ut) 2. GET /api/users/1
- **Testdata:** id = 1
- **Förväntat:** nekas; ingen användarinformation visas (kraven: "Inloggning krävs")
- **Faktiskt:** 401 Unauthorized
- **Resultat:** PASS
- **Automatiserat som:** Postman, "TM-USER-18 Utloggad hämtar användare" (`postman/users.postman_collection.json`)

### TM-USER-19: Inloggad användare frågar efter ett id som inte finns

- **Teknik:** ekvivalensklass (id som inte finns)
- **Förutsättningar:** inloggad som test1 (id 1); ingen användare med id 999
- **Steg:** 1. POST /api/auth/login med [test1@example.com](mailto:test1@example.com "‌") / Hemligt123 2. GET /api/users/999
- **Testdata:** id = 999
- **Förväntat:** ingen användare visas, varken den egna eller någon annan
- **Faktiskt:** 403 Forbidden
- **Resultat:** PASS. Anmärkning: 403 i stället för 404. API:et kontrollerar "är det ditt id?" före "finns id:t?", och avslöjar därför inte vilka id:n som finns.
- **Automatiserat som:** Postman, "TM-USER-19 Id som inte finns" (`postman/users.postman_collection.json`)

### TM-USER-20: Id med bokstäver i stället för siffror

- **Teknik:** ekvivalensklass (ogiltigt format på id)
- **Förutsättningar:** inloggad som test1 (id 1)
- **Steg:** 1. POST /api/auth/login med [test1@example.com](mailto:test1@example.com "‌") / Hemligt123 2. GET /api/users/abc
- **Testdata:** id = abc
- **Förväntat:** anropet nekas med ett felmeddelande om att id måste vara siffror
- **Faktiskt:** 404 Not Found, inget felmeddelande om formatet
- **Resultat:** PASS. Anmärkning: anropet nekas, men svaret förklarar inte varför. Adressen kräver ett heltal (`{id:int}`), så ingen endpoint matchar och [http://ASP.NET](http://ASP.NET "smartCard-inline")  svarar 404 innan endpointens kod körs.
- **Automatiserat som:** Postman, "TM-USER-20, Id med bokstäver" (`postman/users.postman_collection.json`)

### TM-USER-21: Id 0 (under lägsta möjliga id)

- **Teknik:** gränsvärde (id börjar på 1, så 0 är precis under)
- **Förutsättningar:** inloggad som test1 (id 1)
- **Steg:** 1. POST /api/auth/login med [test1@example.com](mailto:test1@example.com "‌") / Hemligt123 2. GET /api/users/0
- **Testdata:** id = 0
- **Förväntat:** ingen användare visas (samma som TM-USER-19)
- **Faktiskt:** 403 Forbidden
- **Resultat:** PASS
- **Automatiserat som:** Postman, "TM-USER-21 Id 0" (`postman/users.postman_collection.json`)

---

# Del 2: AUTH (POST och DELETE /api/auth/login)

## AUTH (POST /api/auth/login)

**Status:** manuell utforskning klar 2026-11-28 (Daniel). 10 testfall. TM-AUTH-06 rättad 2026-11-29 (commit 2f38cf4). Felmeddelandet ändrat 2026-12-01 (commit c86b95b) och TM-AUTH-04, 05, 06, 08 och 09 omkörda med PASS. TM-AUTH-10 rättad 2026-12-10 (PR #42) och omkörd med PASS. Nu 10 PASS. Integrationstester för TM-AUTH-01–03 klara 2026-12-06 (branch feature-login-integration-tests, PR #22 mergad 2026-12-08). TM-AUTH-23 (SQL-injektion) står i del 4, kortet är fullt.

**Automatiserat (xUnit):**
- Enhetstester av LoginRules för TM-AUTH-04–09 (`simple-auctions.Tests/Rules/LoginRulesTests.cs`).
- Enhetstester av endpointen för TM-AUTH-01–09 (`simple-auctions.Tests/Endpoints/AuthEndpointsTests.cs`). Handlern är en egen metod (`LoginUserAsync`) och testas med NSubstitute (fejkad IUserRepository, hasher och session). Testerna kontrollerar statuskod, body (felmeddelande eller användare) och om repositoryt, hashern och sessionen anropas.
- Integrationstester för TM-AUTH-01–03 (`simple-auctions.IntegrationTests/Endpoints/AuthEndpointsTests.cs`, 2026-12-06). Riktig HTTP genom hela API:et mot testdatabasen via ApiFactory (WebApplicationFactory). Användaren seedas med SQL (`TestDatabase.CreateUserAsync`) och databasen töms före och efter varje test. Testerna kontrollerar statuskod, body, Set-Cookie och om sessionen fungerar (GET /api/auth/login med samma klient).
- Integrationstest för TM-AUTH-10 i samma fil (2026-12-10), se TM-AUTH-10.

**Automatiserat (Postman, API-tester):** TM-AUTH-01 och TM-AUTH-10 i `postman/auth.postman_collection.json` (commit b2e837c). Setup-mappen tömmer cookie-burken och skapar en egen användare med unik e-post, så testerna inte beror på befintlig data. Bas-URL:en ligger i samlingsvariabeln `BASE_URL`. Båda är gröna, även med Newman i CI (2026-12-10).

Kända gränser i koden (Rules/LoginRules.cs, anropas från AuthEndpoints.cs): e-post högst 254 tecken, lösenord högst 128 tecken. Tom e-post, tomt lösenord, lösenord med bara blanktecken eller för lång indata ger 400 med "A valid email and password are required." (före 2026-12-01: "Email and password are required."). Okänd e-post och fel lösenord ger båda 401 med tom body. Lösenordet kontrolleras med `IsNullOrWhiteSpace`, samma som registreringen.

Gemensamt: **Förutsättning** API:et körs lokalt (http://localhost:5000), ingen sessionscookie i Postman. Testanvändare testlogin@example.test / Test1234! registrerad via POST /api/users. **Steg** POST /api/auth/login med JSON-body. Körda i Postman på feature-login-user (lokalt).

### TM-AUTH-01: Rätt e-post och lösenord

- **Teknik:** ekvivalensklass (giltiga inloggningsuppgifter)
- **Testdata:** testlogin@example.test / Test1234!
- **Förväntat:** 200 med användarens id och e-post, sessionscookie sätts
- **Faktiskt:** 200, `{ "user": { "id": 1, "email": "testlogin@example.test" } }`, ingen hash i svaret, cookie SimpleAuctions.Session sattes
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_AUTH_01_ValidCredentials_ReturnsOkAndSetsSession` (status 200, rätt användare i body, ingen hash, UserId sparas i sessionen). Postman, "TM-AUTH-01 Valid login returns user and session" (status 200, rätt e-post, svarets Set-Cookie innehåller SimpleAuctions.Session, ingen passwordHash). Integrationstest, `TM_AUTH_01_ValidCredentials_ReturnsUserAndStartsSession` (riktig HTTP: status 200, seedat id och e-post, ingen passwordHash, Set-Cookie med SimpleAuctions.Session, GET med samma klient ger authenticated = true och samma id).

### TM-AUTH-02: Registrerad e-post med fel lösenord

- **Teknik:** ekvivalensklass (fel lösenord)
- **Testdata:** testlogin@example.test / FelLosenord1!
- **Förväntat:** 401, avslöjar inte om e-posten finns, ingen cookie
- **Faktiskt:** 401, tom body, ingen cookie
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_AUTH_02_WrongPassword_ReturnsUnauthorized` (kontrollerar också att lösenordet verkligen prövas). Integrationstest, `TM_AUTH_02_WrongPassword_ReturnsUnauthorized` (riktig HTTP: status 401, tom body, ingen Set-Cookie, GET med samma klient ger 401). Postman, "TM-AUTH-02 Wrong password returns 401" (`postman/auth.postman_collection.json`)

### TM-AUTH-03: E-post som inte är registrerad

- **Teknik:** ekvivalensklass (okänd användare)
- **Testdata:** finnsinte@example.test / Test1234!
- **Förväntat:** 401, samma svar som TM-AUTH-02
- **Faktiskt:** 401, tom body, ingen cookie; identiskt med TM-AUTH-02
- **Resultat:** PASS. Anmärkning: samma svar för okänd e-post och fel lösenord, så API:et avslöjar inte vilka e-postadresser som är registrerade. Svarstiden skiljer sig dock, eftersom lösenordet inte hashas för okänd e-post (accepterad risk, se Risk 4 i docs/begransningar-och-risker.md).
- **Automatiserat som:** xUnit, `TM_AUTH_03_UnknownEmail_ReturnsUnauthorized` (kontrollerar att hashern inte anropas). Integrationstest, `TM_AUTH_03_UnknownEmail_ReturnsUnauthorized` (riktig HTTP med en annan användare i databasen: samma kontroller som TM-AUTH-02). Postman, "TM-AUTH-03 Unknown email returns 401" (`postman/auth.postman_collection.json`)

### TM-AUTH-04: Tom e-post

- **Teknik:** ekvivalensklass (saknad/tom e-post)
- **Testdata:** "" / Test1234!
- **Förväntat (2026-11-28):** 400, "Email and password are required."
- **Faktiskt (2026-11-28):** 400, "Email and password are required."
- **Resultat (2026-11-28):** PASS. Anmärkning: meddelandet säger inte vilket fält som är fel (jfr TM-USER-03).
- **Omkörning 2026-12-01 (nytt meddelande):** 400, "A valid email and password are required." – PASS
- **Automatiserat som:** xUnit, `TM_AUTH_04_EmptyEmail_ReturnsError` (LoginRules) och `EmptyOrWhiteSpaceInput_ReturnsBadRequest`, rad TM-AUTH-04 (endpoint). Postman, "TM-AUTH-04 Empty email returns 400" (`postman/auth.postman_collection.json`)

### TM-AUTH-05: Tomt lösenord

- **Teknik:** ekvivalensklass (saknat/tomt lösenord)
- **Testdata:** testlogin@example.test / ""
- **Förväntat (2026-11-28):** 400, "Email and password are required."
- **Faktiskt (2026-11-28):** 400, "Email and password are required."
- **Resultat (2026-11-28):** PASS
- **Omkörning 2026-12-01 (nytt meddelande):** 400, "A valid email and password are required." – PASS
- **Automatiserat som:** xUnit, `TM_AUTH_05_EmptyPassword_ReturnsError` (LoginRules) och `EmptyOrWhiteSpaceInput_ReturnsBadRequest`, rad TM-AUTH-05 (endpoint). Postman, "TM-AUTH-05 Empty password returns 400" (`postman/auth.postman_collection.json`)

### TM-AUTH-06: Lösenord med bara mellanslag

- **Teknik:** felgissning (inloggningen använde IsNullOrEmpty, registreringen IsNullOrWhiteSpace)
- **Testdata:** testlogin@example.test / "     " (5 mellanslag)
- **Förväntat:** 400, samma bedömning som vid registrering (jfr TM-USER-06)
- **Faktiskt (2026-11-28):** 401, tom body
- **Resultat (2026-11-28):** FAIL. Bugg: "BUGG: Inloggning godkänner lösenord med bara mellanslag (401 i stället för 400)".
- **Rättning:** commit 2f38cf4, lösenordet kontrolleras med IsNullOrWhiteSpace i Rules/LoginRules.cs. Enhetstestet var rött före rättningen och grönt efter.
- **Omkörning 2026-11-29:** 400, "Email and password are required." – PASS
- **Omkörning 2026-12-01 (nytt meddelande):** 400, "A valid email and password are required." – PASS
- **Automatiserat som:** xUnit, `TM_AUTH_06_WhiteSpacePassword_ReturnsError` (LoginRules) och `EmptyOrWhiteSpaceInput_ReturnsBadRequest`, rad TM-AUTH-06 (endpoint). Postman, "TM-AUTH-06 Password with only spaces returns 400" (`postman/auth.postman_collection.json`)

### TM-AUTH-07: E-post på 254 tecken

- **Teknik:** gränsvärde (största tillåtna)
- **Testdata:** 241 "a" + "@example.test" (254 tecken, kontrollerat med console.log) / Test1234!
- **Förväntat:** 401 (passerar längdkontrollen, ingen användare hittas)
- **Faktiskt:** 401, tom body
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_AUTH_07_EmailAtMaxLength_ReturnsNull` (LoginRules) och `InputAtMaxLength_PassesValidation`, rad TM-AUTH-07 (endpoint: inte 400, och repositoryt anropas med hela e-posten)

### TM-AUTH-08: E-post på 255 tecken

- **Teknik:** gränsvärde (ett över största tillåtna)
- **Testdata:** 242 "a" + "@example.test" (255 tecken, kontrollerat med console.log) / Test1234!
- **Förväntat (2026-11-28):** 400, "Email and password are required."
- **Faktiskt (2026-11-28):** 400, "Email and password are required."
- **Resultat (2026-11-28):** PASS. Anmärkning: meddelandet säger att e-post och lösenord krävs, men båda skickades – felet gäller längden.
- **Omkörning 2026-12-01 (nytt meddelande):** 400, "A valid email and password are required." – PASS. Anmärkningen är åtgärdad.
- **Automatiserat som:** xUnit, `TM_AUTH_08_EmailAboveMaxLength_ReturnsError` (LoginRules) och `TooLongInput_ReturnsBadRequest`, rad TM-AUTH-08 (endpoint). Postman, "TM-AUTH-08 Email with 255 characters returns 400" (`postman/auth.postman_collection.json`)

### TM-AUTH-09: Lösenord på 128 och 129 tecken

- **Teknik:** gränsvärde (128 största tillåtna, 129 ett över)
- **Testdata:** testlogin@example.test / 128 "a", sedan 129 "a" (kontrollerat med console.log)
- **Förväntat (2026-11-28):** 128: 401 (passerar längdkontrollen, fel lösenord); 129: 400, "Email and password are required."
- **Faktiskt (2026-11-28):** 128: 401, tom body; 129: 400, "Email and password are required."
- **Resultat (2026-11-28):** PASS. Anmärkning: samma missvisande meddelande som TM-AUTH-08.
- **Omkörning 2026-12-01 (nytt meddelande, 129 tecken):** 400, "A valid email and password are required." – PASS. Anmärkningen är åtgärdad. 128 tecken kördes inte om (401 utan meddelande, påverkas inte).
- **Automatiserat som:** xUnit, `TM_AUTH_09_PasswordAtMaxLength_ReturnsNull` och `TM_AUTH_09_PasswordAboveMaxLength_ReturnsError` (LoginRules), samt `InputAtMaxLength_PassesValidation` (128) och `TooLongInput_ReturnsBadRequest` (129), rad TM-AUTH-09 (endpoint)

### TM-AUTH-10: Anrop helt utan body

- **Teknik:** felgissning (ingen rad i endpointen hanterar saknad body)
- **Testdata:** ingen body (Body = none)
- **Förväntat:** 400, ingen krasch
- **Faktiskt (2026-11-28):** 500 Internal Server Error (ProblemDetails)
- **Resultat (2026-11-28):** FAIL. Anmärkning: loggen visar BadHttpRequestException från modellbindningen, som UseExceptionHandler() i Program.cs gör om till 500. Troligen samma för alla endpoints med JSON-body (ej verifierat). Bugg: "BUGG: Anrop utan body ger 500 i stället för 400".
- **Rättning:** PR #42. Integrationstestet först (commit 40975b7, rött med 500), sedan StatusCodeSelector på UseExceptionHandler i Program.cs (commit 4f62868), så att BadHttpRequestException får sin egen statuskod (400). Buggen fanns bara i miljön Development (ThrowOnBadRequest), därför hittade integrationstesterna (miljön Testing) den inte förut. Samma rättning gav 400 för TM-AUC-20, 23, 24 och 28.
- **Omkörning 2026-12-10:** 400 – PASS, lokalt och med Newman i CI.
- **Automatiserat som:** integrationstest, `TM_AUTH_10_MissingBody_ReturnsBadRequest` (API:et i Development: status 400). Postman, "TM-AUTH-10 Missing body returns 400" (buggnoteringen i namnet borttagen i PR #45). Kan inte enhetstestas, eftersom felet uppstår i modellbindningen innan handlern körs.

### Integrationstester (TM-AUTH-01–03)

Klara 2026-12-06 (branch feature-login-integration-tests). PR #22 öppnad 2026-12-07 ovanpå PR #20 (mergad samma dag) och mergad till dev 2026-12-08. Upplägget följer kursguiden del 4, steg 8 och 12. Varje del av testerna har en felkontroll som gav rött från testets egen kontroll (se [TEST]-kommentarerna på kortet POST /api/auth/login).

- **Testdata:** användaren seedas direkt med SQL (`TestDatabase.CreateUserAsync`, som returnerar det nya id:t) i stället för via POST /api/users. Då testar testerna bara inloggningen och går inte sönder om registreringen ändras. Hashen skapas med samma PasswordHasher som appen använder.
- **Klient:** varje test börjar med en ny klient utan session.

**`TM_AUTH_01_ValidCredentials_ReturnsUserAndStartsSession`**

- **Given:** en användare finns i testdatabasen (id från CreateUserAsync, testlogin@example.test, hash av Test1234!)
- **When:** POST /api/auth/login med rätt e-post och lösenord, från en klient som hanterar cookies
- **Then:** status 200; body innehåller user med seedat id och e-post; ingen passwordHash i body; Set-Cookie innehåller SimpleAuctions.Session; GET /api/auth/login med samma klient ger 200, authenticated = true och samma id

**`TM_AUTH_02_WrongPassword_ReturnsUnauthorized`**

- **Given:** samma seedade användare, ny klient utan session
- **When:** POST /api/auth/login med rätt e-post och fel lösenord (FelLosenord1!)
- **Then:** status 401; tom body; ingen Set-Cookie; GET /api/auth/login med samma klient ger 401

**`TM_AUTH_03_UnknownEmail_ReturnsUnauthorized`**

- **Given:** samma seedade användare (så att tabellen inte är tom), ny klient utan session
- **When:** POST /api/auth/login med finnsinte@example.test och Test1234!
- **Then:** samma asserts som TM-AUTH-02, så API:et avslöjar inte vilka e-postadresser som finns

## AUTH (DELETE /api/auth/login)

**Status:** Postman-testning och xUnit-enhetstester klara 2026-12-01 (Aythami). 4 testfall (TM-AUTH-19–22 i Postman; TM-AUTH-19 och TM-AUTH-21 även i xUnit), alla PASS.

Gemensamt: **Förutsättning** API:et körs lokalt ([http://localhost:5000).](http://localhost:5000). "‌") **Steg** setup registrerar unik användare och loggar in via POST /api/auth/login, sedan körs utloggnings- och verifieringsanrop utan body. Körda på feature-test_delete-loggaut.

### TM-AUTH-19: Logga ut som inloggad användare

- **Teknik:** ekvivalensklass / tillståndsövergång (inloggad till utloggad)
- **Förutsättningar:** inloggad användare med aktiv sessionscookie `SimpleAuctions.Session`
- **Steg:** 1. POST /api/auth/login (setup) 2. DELETE /api/auth/login
- **Testdata:** aktiv sessionscookie `SimpleAuctions.Session`
- **Förväntat:** 204 No Content, tom body och `Set-Cookie` som raderar `SimpleAuctions.Session`
- **Faktiskt:** 204 No Content, tom body, `Set-Cookie: SimpleAuctions.Session=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/`
- **Resultat:** PASS
- **Automatiserat som:** Postman (DeleteLogOut / 01-TM-AUTH-19-LogoutWhenLoggedIn); xUnit (LogoutTest.Logout\_ReturnsNoContent\_ClearSessionAndDeleteCookieTest)

### TM-AUTH-20: Kontrollera att sessionen tömdes efter utloggning

- **Teknik:** tillståndsövergång (verifiering efter utloggning)
- **Förutsättningar:** användaren har nyss loggat ut (TM-AUTH-19)
- **Steg:** 1. DELETE /api/auth/login 2. GET /api/auth/login
- **Testdata:** ingen aktiv session
- **Förväntat:** 401 Unauthorized
- **Faktiskt:** 401 Unauthorized
- **Resultat:** PASS
- **Automatiserat som:** Postman (DeleteLogOut / 02-TM-AUTH-20-VerifySessionClearedAfterLogout)

### TM-AUTH-21: Logga ut när ingen inloggning finns

- **Teknik:** ekvivalensklass / idempotens (redan utloggad)
- **Förutsättningar:** ingen aktiv inloggning
- **Steg:** 1. DELETE /api/auth/login
- **Testdata:** ingen sessionscookie
- **Förväntat:** 204 No Content, tom body (idempotent)
- **Faktiskt:** 204 No Content, tom body
- **Resultat:** PASS. Anmärkning: svarar alltid 204 även utan session, så uppföljningskoll krävs för att bevisa rensning.
- **Automatiserat som:** Postman (DeleteLogOut / 03-TM-AUTH-21-LogoutWhenNotLoggedIn); xUnit (LogoutTest.Logout\_ReturnsNoContent\_WhenCalledWithoutActiveSession)

### TM-AUTH-22: Återanvända gammal sessionscookie efter utloggning

- **Teknik:** säkerhetstest / tillståndsövergång (serversidesrensning)
- **Förutsättningar:** `SimpleAuctions.Session` sparad före utloggning; användaren har loggat ut med DELETE /api/auth/login
- **Steg:** 1. Spara cookie vid inloggning 2. DELETE /api/auth/login 3. GET /api/auth/login med gammal Cookie-header
- **Testdata:** gammal `SimpleAuctions.Session`-cookie
- **Förväntat:** 401 Unauthorized (bevisar att `Session.Clear()` tömt sessionen på servern)
- **Faktiskt:** 401 Unauthorized
- **Resultat:** PASS
- **Automatiserat som:** Postman (DeleteLogOut / 04-TM-AUTH-22-OldCookieRejectedAfterLogout)

---

# Del 3: AUC (GET /api/auctions/{id})

## AUC (GET /api/auctions/{id})

**Status:** manuell utforskning/Postman klar 2026-12-01 och xUnit-enhetstester klara 2026-12-01 (Aythami). 8 testfall (TM-AUC-01–08 i Postman, TM-AUC-01–06 och TM-AUC-08 i xUnit), alla PASS.

Kända gränser och regler i koden (AuctionEndpoints.cs / BidRepository.cs): ingen inloggning krävs. Svaret beräknar `ended` (`DateTimeOffset.UtcNow >= auction.EndTime`), `currentPrice` (högsta budet eller `null` om bud saknas), `winnerId` (högsta budgivarens `buyerId` om `ended` är `true`, annars `null`) och `bids` (sorterade efter `amount DESC, id`). Route constraint `{id:int}` gör att icke-heltal inte matchar endpointen och ger 404.

Gemensamt: **Förutsättning** API:et körs lokalt ([http://localhost:5000)](http://localhost:5000) "‌") utan inloggning (Postman) respektive NSubstitute-mockar för IAuctionRepository och IBidRepository (xUnit i `simple-auctions.Tests/Endpoints/AuctionEndpointsTests.cs`). **Steg** GET /api/auctions/{id} utan body (Postman) / `AuctionEndpoints.GetActionByIdAsync` (xUnit). Körda på feature-test_auction-bid-result.

### TM-AUC-01: Visa avslutad auktion med bud och vinnare

- **Teknik:** ekvivalensklass (avslutad auktion med bud)
- **Förutsättningar:** auktion 3 ("Signerat Oljemåleri - Skärgårdsmotiv") avslutades 2026-11-20T20:00:00Z och har 3 bud (högsta bud 3200.00 från buyerId 4)
- **Steg:** 1. GET /api/auctions/3
- **Testdata:** id = 3
- **Förväntat:** 200; `ended` = true, `currentPrice` = 3200.00, `winnerId` = 4 och `bids` med 3 bud i fallande beloppsordning
- **Faktiskt:** 200, `{ "id": 3, "ended": true, "currentPrice": 3200.00, "winnerId": 4, "bids": [3200.00, 3000.00, 2500.00] }`
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-AUC-01-EndedAuctionWithBids); xUnit (`GetAuctionById_ReturnsEndedWithWinnerWithExistBids`)

### TM-AUC-02: Visa pågående auktion med bud

- **Teknik:** ekvivalensklass (pågående auktion med bud)
- **Förutsättningar:** auktion 1 ("Vintage Rolex Submariner 1985") pågår till 2026-12-15T18:00:00Z och har 4 bud (högsta bud 52500.00)
- **Steg:** 1. GET /api/auctions/1
- **Testdata:** id = 1
- **Förväntat:** 200; `ended` = false, `currentPrice` = 52500.00, `winnerId` = null (auktionen pågår) och `bids` med 4 bud i fallande beloppsordning
- **Faktiskt:** 200, `{ "id": 1, "ended": false, "currentPrice": 52500.00, "winnerId": null, "bids": [52500.00, 50000.00, 47500.50, 45000.00] }`
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-AUC-02-OngoingAuctionWithBids); xUnit (`GetAuctionById_ReturnsOk_WhenAuctionExist`)

### TM-AUC-03: Visa pågående auktion utan bud

- **Teknik:** ekvivalensklass (auktion utan bud)
- **Förutsättningar:** auktion 6 ("SteamController v2") pågår till 2026-12-20T10:00:00Z och saknar bud
- **Steg:** 1. GET /api/auctions/6
- **Testdata:** id = 6
- **Förväntat:** 200; `ended` = false, `currentPrice` = null, `winnerId` = null och tom `bids`-lista []
- **Faktiskt:** 200, `{ "id": 6, "ended": false, "currentPrice": null, "winnerId": null, "bids": [] }`
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-AUC-03-OngoingAuctionNoBids); xUnit (`GetAuctionById_ReturnsNullPriceAndNoWinner_WhenActiveAuctionNoBids`)

### TM-AUC-04: Hämta auktion med id som inte finns

- **Teknik:** gränsvärde (ett över högsta befintliga id 6) / ekvivalensklass (saknat id)
- **Förutsättningar:** databasen innehåller auktioner med id 1–6; id 7 finns inte
- **Steg:** 1. GET /api/auctions/7
- **Testdata:** id = 7
- **Förväntat:** 404 Not Found
- **Faktiskt:** 404 Not Found
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-AUC-04-AuctionNotFound); xUnit (`GetAuctionById_ReturnsNotFound_WhenAuctionDoesNotExist`)

### TM-AUC-05: Hämta auktion med id = 0

- **Teknik:** gränsvärde (under lägsta giltiga AUTO_INCREMENT-id 1)
- **Förutsättningar:** ingen auktion kan ha id 0
- **Steg:** 1. GET /api/auctions/0
- **Testdata:** id = 0
- **Förväntat:** 404 Not Found
- **Faktiskt:** 404 Not Found
- **Resultat:** PASS. Anmärkning: inget felmeddelande i body, API:et skiljer inte mellan ogiltigt id och saknad auktion.
- **Automatiserat som:** Postman (TM-AUC-05-BoundaryIdZero); xUnit (`GetAuctionById_ReturnsNotFound_WhenAuctionDoesNotExist`)

### TM-AUC-06: Hämta auktion med negativt id

- **Teknik:** gränsvärde / ogiltig ekvivalensklass (negativt heltal)
- **Förutsättningar:** ingen auktion kan ha negativt id
- **Steg:** 1. GET /api/auctions/-1
- **Testdata:** id = -1
- **Förväntat:** 404 Not Found (alternativt 400 vid explicit id-validering)
- **Faktiskt:** 404 Not Found
- **Resultat:** PASS. Anmärkning: negativt id skickas vidare till databasfrågan och ger 404 utan felmeddelande.
- **Automatiserat som:** Postman (TM-AUC-06-NegativeId); xUnit (`GetAuctionById_ReturnsNotFound_WhenAuctionDoesNotExist`)

### TM-AUC-07: Hämta auktion med icke-numeriskt id

- **Teknik:** ekvivalensklass (ogiltigt format på id)
- **Förutsättningar:** endpointen har route constraint `{id:int}`
- **Steg:** 1. GET /api/auctions/abc
- **Testdata:** id = abc
- **Förväntat:** 404 Not Found (matchar inte `{id:int}`)
- **Faktiskt:** 404 Not Found
- **Resultat:** PASS. Anmärkning: ger 404 utan felmeddelande i stället för 400 Bad Request.
- **Automatiserat som:** Postman (TM-AUC-07-InvalidIdFormat)

### TM-AUC-08: Visa avslutad auktion utan bud

- **Teknik:** ekvivalensklass (avslutad auktion utan bud)
- **Förutsättningar:** auktion 8 ("MalmöFF - glas") avslutades 2026-11-28T20:00:00Z och saknar bud (samt NSubstitute-mock i xUnit)
- **Steg:** 1. GET /api/auctions/8 (Postman) / AuctionEndpoints.GetActionByIdAsync(8, auctionRepo, bidRepo) (xUnit)
- **Testdata:** id = 8, bids = []
- **Förväntat:** 200; `ended` = true, `currentPrice` = null, `winnerId` = null, `bids` = []
- **Faktiskt:** 200, `{ "id": 8, "name": "MalmöFF - glas", "ended": true, "currentPrice": null, "winnerId": null, "bids": [] }`
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-AUC-08-EndedAuctionWithoutBids); xUnit (`GetAuctionById_ReturnsEndedWithNoWinner_WhenEndedAuctionHasNoBids`)

---

# Del 4: AUTH (GET /api/auth/login)

## AUTH (GET /api/auth/login)

**Status:** manuell utforskning klar 2026-11-29 (Daniel). 8 testfall: 8 PASS. Alla grenar i endpointen är testade: ingen session (TM-AUTH-11, 13, 14, 15, 18), session men användaren finns inte (TM-AUTH-16) och giltig session (TM-AUTH-12, 17). Enhetstester för TM-AUTH-11 och 17 klara 2026-12-03. Integrationstester för alla 8 testfall klara 2026-12-06: TM-AUTH-11 i PR #20 (mergad 2026-12-07), TM-AUTH-12–18 i PR #29 (mergad 2026-12-08).

**Testnivåer:**
- **Enhetstester (xUnit + NSubstitute), klara 2026-12-03:** TM-AUTH-11 och TM-AUTH-17 i `simple-auctions.Tests/Endpoints/AuthEndpointsTests.cs`. GET-handlern är utbruten till en egen metod (`CheckCurrentLoginAsync`, commit 4b0e979, beteendet oförändrat). TM-AUTH-11 testar GET-handlern med en tom fejkad session. TM-AUTH-17 testar POST-handlern (`LoginUserAsync`), eftersom det är där sessionen inte rensas vid fel lösenord. Båda har felkontroller som gav rött från testets egen kontroll.
- **Integrationstester (xUnit + WebApplicationFactory + testdatabas), klara 2026-12-06:** TM-AUTH-11–18 i `simple-auctions.IntegrationTests/Endpoints/AuthEndpointsTests.cs`, ett test per testfall. Riktig HTTP genom hela API:et, databasen töms före och efter varje test. Användaren seedas med SQL (`CreateUserAsync`), och i TM-AUTH-16 raderas den med `DeleteUserAsync`. Inloggning och utloggning i Given kontrolleras med en guard (200 resp. 204), så att ett rött test pekar på rätt steg. När ett eget cookievärde ska skickas (TM-AUTH-14, 15, 18) används en klient utan automatisk cookiehantering och en manuell Cookie-header. Felkontroller gjorda för alla utom TM-AUTH-15, se respektive testfall.
- **Bara integrationstester:** TM-AUTH-12 och 16, eftersom en fejkad session som redan innehåller ett värde blir för komplicerad i ett enhetstest. TM-AUTH-13, 14, 15 och 18 handlar om riktiga cookies och middleware.

Gemensamt: **Förutsättning** API:et körs lokalt. Testanvändare testlogin@example.test / Test1234!. **Steg** GET /api/auth/login utan body. Körda i Postman på feature-check-login (lokalt).

### TM-AUTH-11: Utan cookie

- **Teknik:** ekvivalensklass (klient som aldrig loggat in)
- **Testdata:** ingen cookie
- **Förväntat:** 401, tom body, ingen cookie sätts
- **Faktiskt:** 401, tom body, ingen cookie sattes
- **Resultat:** PASS
- **Automatiserat som:** xUnit, `TM_AUTH_11_NoUserIdInSession_ReturnsUnauthorized` (enhetstest: status 401, repositoryt anropas inte). Integrationstest, `TM_AUTH_11_NoCookie_ReturnsUnauthorized` (riktig HTTP mot testdatabasen: status 401; PR #20). Postman, "TM-AUTH-11 GET without cookie returns 401" (`postman/auth.postman_collection.json`)

### TM-AUTH-12: Efter lyckad inloggning

- **Teknik:** ekvivalensklass (inloggad klient med giltig session)
- **Testdata:** inloggad som testlogin@example.test via POST /api/auth/login
- **Förväntat:** 200, authenticated = true, samma id och e-post som inloggningen gav, ingen hash
- **Faktiskt:** 200, `{ "authenticated": true, "user": { "id": 1, "email": "testlogin@example.test" } }`
- **Resultat:** PASS
- **Automatiserat som:** integrationstest, `TM_AUTH_12_AfterLogin_ReturnsAuthenticatedUser` (status 200, authenticated = true, seedat id och e-post, ingen passwordHash). Inget enhetstest, se Testnivåer. Postman, "TM-AUTH-12 GET after login returns the user" (`postman/auth.postman_collection.json`)

### TM-AUTH-13: Efter utloggning

- **Teknik:** ekvivalensklass (utloggad klient)
- **Testdata:** session från TM-AUTH-12, sedan DELETE /api/auth/login
- **Förväntat:** DELETE ger 204 och cookien tas bort; GET ger 401
- **Faktiskt:** DELETE gav 204 och cookien togs bort i Postman; GET gav 401
- **Resultat:** PASS
- **Automatiserat som:** integrationstest, `TM_AUTH_13_AfterLogout_ReturnsUnauthorized` (status 401). Att sessionen rensas på servern visas i TM-AUTH-18.

### TM-AUTH-14: Efter omstart av API:et

- **Teknik:** ekvivalensklass (cookie som pekar på en session som inte längre finns)
- **Testdata:** cookie från inloggning före omstarten
- **Förväntat:** 401, eftersom sessionen ligger i processens minne och försvinner vid omstart (enligt README)
- **Faktiskt:** 401, tom body
- **Resultat:** PASS. Anmärkning: cookien finns kvar hos klienten men sessionen på servern är borta, så alla användare loggas ut när API:et startas om.
- **Automatiserat som:** integrationstest, `TM_AUTH_14_AfterRestart_ReturnsUnauthorized` (omstart = ny WebApplicationFactory; status 401). Begränsning: den nya factoryn kan sakna nycklarna för att läsa cookien, så testet skiljer inte helt mellan "sessionen borta" och "cookien oläslig". Båda ska ge 401.

### TM-AUTH-15: Påhittad cookie

- **Teknik:** felgissning (cookie som servern inte kan läsa, kan det ge krasch/500?)
- **Testdata:** SimpleAuctions.Session = abc123
- **Förväntat:** 401, ingen krasch
- **Faktiskt:** 401, tom body; ingen Set-Cookie i svaret
- **Resultat:** PASS. Anmärkning: servern behandlar en oläslig cookie som ingen session och kraschar inte.
- **Automatiserat som:** integrationstest, `TM_AUTH_15_InvalidCookie_ReturnsUnauthorized` (status 401, tom body, ingen Set-Cookie). Att den manuella Cookie-headern fungerar visas av felkontrollen i TM-AUTH-14.

### TM-AUTH-16: Användaren raderad under aktiv session

- **Teknik:** ekvivalensklass (session med ett id som inte längre finns i databasen)
- **Testdata:** ny testanvändare raderas@example.test (id 2), inloggad, sedan `DELETE FROM simple_auctions.users WHERE id = 2`
- **Förväntat:** 401, eftersom sessionens id inte matchar någon användare
- **Faktiskt:** 401, tom body
- **Resultat:** PASS. Anmärkning: enda testfallet som når grenen "user is null" i endpointen.
- **Automatiserat som:** integrationstest, `TM_AUTH_16_UserDeletedDuringSession_ReturnsUnauthorized` (användaren raderas med `DeleteUserAsync`, guard: 1 rad raderad; status 401). Inget enhetstest, se Testnivåer.

### TM-AUTH-17: Misslyckad inloggning efter lyckad

- **Teknik:** felgissning (POST rensar sessionen först efter lyckad kontroll av lösenordet)
- **Testdata:** inloggad som testlogin@example.test, sedan POST /api/auth/login med FelLosenord1!
- **Förväntat:** POST ger 401; GET ger 200 eftersom den befintliga sessionen inte rensas (nuvarande beteende)
- **Faktiskt:** POST gav 401; GET gav 200, fortfarande inloggad
- **Resultat:** PASS. Anmärkning: en misslyckad inloggning rensar inte en befintlig session (beslut i gruppen 2026-12-16).
- **Automatiserat som:** xUnit, `TM_AUTH_17_FailedLoginAfterSuccess_KeepsSession` (enhetstest av POST-handlern: status 401, lösenordet prövas, sessionen rensas inte och inget nytt UserId sparas). Integrationstest med samma namn (POST ger 401, GET ger 200 med samma id). Postman, "TM-AUTH-17 Session is kept after a failed login" (`postman/auth.postman_collection.json`)

### TM-AUTH-18: Gammal cookie efter utloggning

- **Teknik:** felgissning (en angripare som kopierat cookien innan utloggningen)
- **Testdata:** cookievärdet kopierat före DELETE /api/auth/login och manuellt tillagt igen efteråt
- **Förväntat:** 401, eftersom Session.Clear() tömmer sessionen på servern
- **Faktiskt:** 401, tom body
- **Resultat:** PASS. Anmärkning: utloggningen rensar sessionen på servern, inte bara cookien hos klienten. En kopierad cookie går inte att använda efter utloggning. Samma sak testas från DELETE-hållet i TM-AUTH-22 (del 2).
- **Automatiserat som:** integrationstest, `TM_AUTH_18_OldCookieAfterLogout_ReturnsUnauthorized` (cookien sparas före utloggningen och skickas från en andra klient i samma factory; status 401).

## AUTH (POST /api/auth/login), fortsättning från del 2

### TM-AUTH-23: SQL-injektion i e-posten

- **Teknik:** säkerhetstest / felgissning (SAST-jobbet i CI ser inte indata i våra endpoints, se Risk 5 i docs/begransningar-och-risker.md)
- **Testdata:** e-post `' OR '1'='1` och **rätt** lösenord för en seedad användare (testlogin@example.test / Test1234!). Rätt lösenord är medvetet: om e-posten gick att injicera skulle frågan returnera den seedade användaren och inloggningen lyckas.
- **Förväntat:** 401, tom body, ingen cookie (e-posten behandlas som ett värde, inte som SQL)
- **Faktiskt (2026-12-13):** 401, tom body, ingen Set-Cookie, GET /api/auth/login med samma klient ger 401
- **Resultat:** PASS. Inte kört manuellt i Postman, bara som integrationstest.
- **Felkontroll:** e-posten sattes tillfälligt in i SQL-strängen med `+` i `UserRepository.GetByEmail` (lokalt, inte committat): rött, `Expected: Unauthorized, Actual: OK`. Återställt: grönt.
- **Automatiserat som:** integrationstest, `TM_AUTH_23_SqlInjectionInEmail_ReturnsUnauthorized` i `simple-auctions.IntegrationTests/Endpoints/AuthEndpointsTests.cs` (PR #63). Postman, "TM-AUTH-23 SQL injection in email returns 401" (`postman/auth.postman_collection.json`)

---

# Del 4: Mina sidor (MYBID och MYAUC)

Båda funktionerna är nya och byggda med TDD (Emelianna, 2026-12-08–11, status 2026-12-15). Testerna skrevs före koden, så "Faktiskt" är resultatet när testerna kördes efter att koden var klar.

**Testnivåer (beslut 2026-12-10):** enhetstester för endpointen (låtsasdatabas med NSubstitute), integrationstest för SQL-frågan mot testdatabasen, och Postman bara för adressen och riktig inloggning (två anrop per endpoint), eftersom innehållet redan täcks av integrationstestet.

## MYBID (GET /api/auctions/my-bids, auktioner jag budat på)

**Status:** 5 testfall, alla PASS. PR #38 (mergad 2026-12-10) och PR #52 (Postman).

Krav från uppgiften: en inloggad användare ska kunna se de auktioner den har lagt bud i, även efter att de har avslutats.

### TM-MYBID-01: Inte inloggad

- **Teknik:** ekvivalensklass (nekad åtkomst: ej inloggad)
- **Förutsättningar:** ingen inloggad användare (ingen UserId i sessionen)
- **Steg:** GET /api/auctions/my-bids
- **Testdata:** ingen
- **Förväntat:** 401, och databasen frågas inte
- **Faktiskt:** 401, och GetByBidder anropades inte
- **Resultat:** PASS
- **Automatiserat som:** MyBidAuctionsTests (simple-auctions.Tests/Endpoints), enhetstest med NSubstitute

### TM-MYBID-02: Inloggad användare får sin lista

- **Teknik:** ekvivalensklass (tillåten åtkomst: inloggad)
- **Förutsättningar:** inloggad som användare 2; repositoryt (låtsas-version) returnerar en lista med en avslutad auktion
- **Steg:** GET /api/auctions/my-bids
- **Testdata:** UserId = 2
- **Förväntat:** 200 med exakt den lista som repositoryt gav för användare 2
- **Faktiskt:** 200 med samma lista
- **Resultat:** PASS
- **Automatiserat som:** MyBidAuctionsTests (simple-auctions.Tests/Endpoints), enhetstest med NSubstitute

### TM-MYBID-03: Rätt auktioner hämtas från databasen

- **Teknik:** ekvivalensklass (egna bud, andras bud, pågående och avslutad auktion)
- **Förutsättningar:** tom testdatabas. Tre användare: säljare, budgivare och en annan användare. Tre auktioner: en pågående (slutar om 1 dag), en avslutad (slutade för 1 dag sedan) och en som bara den andra användaren har budat på.
- **Steg:** budgivaren lägger två bud (100 och 200) på den pågående och ett bud (50) på den avslutade. Den andra användaren lägger ett bud (300) på sin auktion. Sedan anropas GetByBidder med budgivarens id.
- **Testdata:** se förutsättningar och steg
- **Förväntat:** den pågående och den avslutade auktionen, var och en bara en gång. Den andra användarens auktion kommer inte med.
- **Faktiskt:** som förväntat
- **Resultat:** PASS
- **Automatiserat som:** AuctionRepositoryTests (simple-auctions.IntegrationTests/Repositories), integrationstest mot testdatabasen

### TM-MYBID-04: Inloggad användare via riktigt HTTP-anrop

- **Teknik:** ekvivalensklass (tillåten åtkomst: inloggad med riktig sessionskaka)
- **Förutsättningar:** API:et körs lokalt. En ny användare registreras (ny e-post varje körning) och loggar in med POST /api/auth/login.
- **Steg:** GET /api/auctions/my-bids
- **Testdata:** e-post "mypages" + Date.now() + "@example.test", lösenord Hemligt123
- **Förväntat:** 200 och en lista
- **Faktiskt:** 200 och en tom lista
- **Resultat:** PASS
- **Automatiserat som:** Postman, samlingen "My pages" (postman/my-pages.postman_collection.json)

### TM-MYBID-05: Utloggad användare via riktigt HTTP-anrop

- **Teknik:** ekvivalensklass (nekad åtkomst: utloggad)
- **Förutsättningar:** samma användare som i TM-MYBID-04 har loggat ut med DELETE /api/auth/login
- **Steg:** GET /api/auctions/my-bids
- **Testdata:** ingen
- **Förväntat:** 401
- **Faktiskt:** 401
- **Resultat:** PASS
- **Automatiserat som:** Postman, samlingen "My pages"

## MYAUC (GET /api/auctions/my-auctions, mina auktioner)

**Status:** 6 testfall, alla PASS. PR #40 (mergad 2026-12-10), PR #52 (Postman) och PR #74 (status, väntar på granskning).

Krav från uppgiften: en inloggad användare ska kunna se sina egna auktioner, även ej påbörjade och avslutade med eller utan bud. Gruppens beslut 2026-12-08: en auktion är "ej påbörjad" så länge inga bud har lagts.

Svaret innehåller för varje auktion: id, name, endTime, bidCount (antal bud), currentPrice (högsta bud, null om inga bud finns), status (Ongoing, Ended, Sold eller Cancelled, från PR #74) och description (från PR #70).

### TM-MYAUC-01: Inte inloggad

- **Teknik:** ekvivalensklass (nekad åtkomst: ej inloggad)
- **Förutsättningar:** ingen inloggad användare (ingen UserId i sessionen)
- **Steg:** GET /api/auctions/my-auctions
- **Testdata:** ingen
- **Förväntat:** 401, och databasen frågas inte
- **Faktiskt:** 401, och GetBySeller anropades inte
- **Resultat:** PASS
- **Automatiserat som:** MyAuctionsTests (simple-auctions.Tests/Endpoints), enhetstest med NSubstitute

### TM-MYAUC-02: Inloggad användare får sin lista

- **Teknik:** ekvivalensklass (tillåten åtkomst: inloggad)
- **Förutsättningar:** inloggad som användare 2; repositoryt (låtsas-version) returnerar en lista med en ej påbörjad auktion (0 bud, inget pris, status Ongoing) och en avslutad auktion (2 bud, högsta bud 250, status Ended)
- **Steg:** GET /api/auctions/my-auctions
- **Testdata:** UserId = 2
- **Förväntat:** 200 med exakt den lista som repositoryt gav för användare 2
- **Faktiskt:** 200 med samma lista
- **Resultat:** PASS
- **Automatiserat som:** MyAuctionsTests (simple-auctions.Tests/Endpoints), enhetstest med NSubstitute

### TM-MYAUC-03: Rätt auktioner, antal bud och högsta bud hämtas från databasen

- **Teknik:** ekvivalensklass (alla fyra lägen för egna auktioner, och en annan säljares auktion)
- **Förutsättningar:** tom testdatabas. En säljare, en budgivare och en annan säljare. Säljaren har fyra auktioner: ej påbörjad (slutar om 1 dag, inga bud), pågående (slutar om 1 dag), avslutad med bud (slutade för 1 dag sedan) och avslutad utan bud (slutade för 1 dag sedan). Den andra säljaren har en auktion.
- **Steg:** budgivaren lägger bud 100 och 150 på den pågående och 200 på den avslutade med bud. Säljaren lägger ett bud (300) på den andra säljarens auktion. Sedan anropas GetBySeller med säljarens id.
- **Testdata:** se förutsättningar och steg
- **Förväntat:** säljarens fyra auktioner, sorterade efter id, med antal bud och högsta bud: ej påbörjad 0 och null, pågående 2 och 150, avslutad med bud 1 och 200, avslutad utan bud 0 och null. Den andra säljarens auktion kommer inte med, trots att säljaren har budat på den.
- **Faktiskt:** som förväntat
- **Resultat:** PASS
- **Automatiserat som:** AuctionRepositoryTests (simple-auctions.IntegrationTests/Repositories), integrationstest mot testdatabasen

### TM-MYAUC-04: Inloggad användare via riktigt HTTP-anrop

- **Teknik:** ekvivalensklass (tillåten åtkomst: inloggad med riktig sessionskaka)
- **Förutsättningar:** API:et körs lokalt. En ny användare registreras (ny e-post varje körning) och loggar in med POST /api/auth/login.
- **Steg:** GET /api/auctions/my-auctions
- **Testdata:** e-post "mypages" + Date.now() + "@example.test", lösenord Hemligt123
- **Förväntat:** 200 och en lista
- **Faktiskt:** 200 och en tom lista
- **Resultat:** PASS
- **Automatiserat som:** Postman, samlingen "My pages" (postman/my-pages.postman_collection.json)

### TM-MYAUC-05: Utloggad användare via riktigt HTTP-anrop

- **Teknik:** ekvivalensklass (nekad åtkomst: utloggad)
- **Förutsättningar:** samma användare som i TM-MYAUC-04 har loggat ut med DELETE /api/auth/login
- **Steg:** GET /api/auctions/my-auctions
- **Testdata:** ingen
- **Förväntat:** 401
- **Faktiskt:** 401
- **Resultat:** PASS
- **Automatiserat som:** Postman, samlingen "My pages"

### TM-MYAUC-06: Varje auktion visar sin status från databasen

- **Teknik:** ekvivalensklass (två olika lägen: pågående och avbruten)
- **Förutsättningar:** tom testdatabas. En säljare med två auktioner som båda slutar om 1 dag. Den andra auktionen har fått status Cancelled (som när en admin avbryter den).
- **Steg:** sätt status Cancelled på den andra auktionen med SetAuctionStatusAsync. Anropa sedan GetBySeller med säljarens id.
- **Testdata:** se förutsättningar och steg
- **Förväntat:** den första auktionen har status Ongoing (databasens standardvärde) och den andra har status Cancelled
- **Faktiskt:** som förväntat
- **Resultat:** PASS
- **Automatiserat som:** AuctionRepositoryTests (simple-auctions.IntegrationTests/Repositories), integrationstest mot testdatabasen. TDD: rött test först (kompilerade inte utan Status), sedan grönt (PR #74).
- **Varför statusen sätts i testet:** databasens event uppdaterar status en gång i minuten. Om testet väntade på det skulle det bli långsamt och instabilt.

## Köp nu och Mina auktioner (kontroll 2026-12-15)

Ett Köp nu sparas som ett vanligt bud med Köp nu-priset (PR #71). Därför räknas det med i bidCount, och currentPrice blir Köp nu-priset. Statusen blir Sold. Kontrollerat genom att läsa koden, inget eget testfall.

---

# Del 5: BID (GET och POST /api/auctions/{id}/bids)

## BID (GET /api/auctions/{id}/bids)

**Status:** manuell utforskning klar 2026-11-27, Postman/Newman och integrationstester klara 2026-12-01 (PR #3), enhetstester med NSubstitute 2026-12-03 (PR #13, väntar på granskning) (Danial). 4 testfall, alla PASS.

Kända gränser i koden (BidEndpoints.cs / BidRepository.cs): ingen inloggning krävs. 404 om auktionen inte finns. Buden sorteras i SQL med högsta budet först. Route constraint `{id:int}` gör att icke-heltal inte matchar endpointen och ger 404.

Gemensamt: **Förutsättning** API:et körs lokalt (http://localhost:5000). **Steg** GET /api/auctions/{id}/bids utan body.

### TM-BID-01: Visa bud för auktion som inte finns

- **Teknik:** ekvivalensklass (ogiltigt auktions-id)
- **Förutsättningar:** auktionen finns inte
- **Testdata:** id = 1 i tom databas (manuellt); id 999, 0, -1 (xUnit)
- **Förväntat:** 404
- **Faktiskt:** 404
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-BID-01 Auction not found); xUnit (`TM_BID_01_AuctionDoesNotExist_ReturnsNotFound`, [Theory] med id 999, 0, -1, kontrollerar också att buden aldrig hämtas)

### TM-BID-02: Bud visas med högsta budet först

- **Teknik:** ekvivalensklass (giltig auktion med flera bud)
- **Förutsättningar:** auktion med bud 100, 300, 200 (inlagda i den ordningen); i Postman skapar Setup-mappen egen data
- **Testdata:** bud 100/200/300
- **Förväntat:** 200 OK, ordning 300, 200, 100
- **Faktiskt:** 200 OK, ordning 300, 200, 100
- **Resultat:** PASS. Anmärkning: avsiktlig feländring (DESC → ASC i SQL) gjorde testet rött, återställt.
- **Automatiserat som:** Postman (TM-BID-02 Bids highest first); xUnit integration (`TM_BID_02_GetByAuction_ReturnsBidsHighestFirst`); xUnit enhetstest (`AuctionExists_ReturnsOkWithBids`, 200 med buden)

### TM-BID-03: Auktion utan bud ger tom lista

- **Teknik:** gränsvärde (0 bud)
- **Förutsättningar:** auktion utan bud; i Postman skapar Setup-mappen egen auktion
- **Förväntat:** 200 OK, []
- **Faktiskt:** 200 OK, []
- **Resultat:** PASS
- **Automatiserat som:** Postman (TM-BID-03 No bids returns empty list); xUnit integration (`TM_BID_03_GetByAuction_NoBids_ReturnsEmptyList`)

### TM-BID-04: Ogiltigt auktions-id (bokstäver)

- **Teknik:** ekvivalensklass (ogiltig indata, ej heltal)
- **Testdata:** id = abc
- **Förväntat:** 404, ingen krasch
- **Faktiskt:** 404 Not Found
- **Resultat:** PASS. Anmärkning: routen `{id:int}` stoppar anropet innan endpointens kod körs, därför går det inte att enhetstesta.
- **Automatiserat som:** Postman (TM-BID-04 Invalid id returns 404)

## BID (POST /api/auctions/{id}/bids)

**Status:** manuell utforskning 2026-11-29 (Danial). Budregler byggda med TDD och omkörda 2026-12-04, PR #16 mergad 2026-12-08. TM-BID-14 PR #39 och #41 (2026-12-10), TM-BID-11 i Postman PR #46 och TM-BID-22 PR #51 (2026-12-11). TM-BID-23 PR #76 (2026-12-15). TM-BID-24 och 25 (samtidiga bud) PR #79 (2026-12-16).

Gemensamt: **Förutsättning** API:et körs lokalt, inloggad som testanvändare (om inget annat står). **Steg** POST /api/auctions/{id}/bids med body enligt testdata.

### TM-BID-05: Bud lika med högsta bud

- **Teknik:** gränsvärde (gränsen = högsta bud)
- **Testdata:** auktion med högsta bud 100, bud 100 (2026-11-29). Omkörning: högsta bud 300, bud 300.
- **Förväntat:** 400 (gruppbeslut 1/12: minst 5 % högre än högsta bud)
- **Faktiskt 2026-11-29:** 201, budet sparades. FAIL, regeln saknades.
- **Omkörning 2026-12-04:** 400, "Bid must be at least 5% higher than the highest bid." PASS
- **Automatiserat som:** Postman/Newman (post-bids, egen auktion i Setup), xUnit enhetstester (BidRulesTests och BidEndpointsTests), integrationstest i BidRepositoryTests (inget bud sparas, fortfarande 3 bud i databasen)

### TM-BID-06: Bud lägre än högsta bud

- **Teknik:** ekvivalensklass (under högsta bud)
- **Testdata:** högsta bud 100, bud 50 (2026-11-29). Omkörning: högsta bud 300, bud 250.
- **Förväntat:** 400
- **Faktiskt 2026-11-29:** 201, budet sparades. FAIL, regeln saknades.
- **Omkörning 2026-12-04:** 400, "Bid must be at least 5% higher than the highest bid." PASS
- **Automatiserat som:** Postman/Newman (post-bids), xUnit enhetstester (gränsvärden 104,99 och 105)

### TM-BID-07: Bud på 0

- **Teknik:** gränsvärde (gränsen mellan 0 och större än 0)
- **Testdata:** {"amount": 0}
- **Förväntat:** 400
- **Faktiskt 2026-11-29:** 201, budet sparades. FAIL, regeln saknades.
- **Omkörning 2026-12-04:** 400, "Amount must be greater than zero." PASS
- **Automatiserat som:** xUnit `TM_BID_07_08` ([Theory] med 0, -1, -10). Postman, "TM-BID-07 Bid 0 returns 400" (`postman/post-bids.postman_collection.json`)

### TM-BID-08: Negativt bud

- **Teknik:** ekvivalensklass (negativt belopp)
- **Testdata:** {"amount": -10}
- **Förväntat:** 400
- **Faktiskt 2026-11-29:** 201, budet sparades. FAIL, regeln saknades.
- **Omkörning 2026-12-04:** 400, "Amount must be greater than zero." PASS
- **Automatiserat som:** xUnit `TM_BID_07_08` ([Theory] med 0, -1, -10). Postman, "TM-BID-08 Negative bid returns 400" (`postman/post-bids.postman_collection.json`)

### TM-BID-09: Bud med tre decimaler

- **Teknik:** gränsvärde (gränsen = två decimaler)
- **Testdata:** {"amount": 200.123}
- **Förväntat:** 400, "Amount must have at most two decimal places."
- **Faktiskt:** 400, "Amount must have at most two decimal places."
- **Resultat:** PASS (2026-11-29)
- **Automatiserat som:** Postman, "TM-BID-09 Bid with three decimals returns 400" (`postman/post-bids.postman_collection.json`)

### TM-BID-10: Bud på auktion som inte finns

- **Teknik:** ekvivalensklass (auktions-id som inte finns)
- **Testdata:** auktion 9999 (manuellt), 99999 (Postman), {"amount": 100}
- **Förväntat:** 404
- **Faktiskt:** 404, tom body
- **Resultat:** PASS. Förbättringsförslag: lägg till ett felmeddelande.
- **Automatiserat som:** Postman/Newman (post-bids), xUnit BidEndpointsTests. Avsiktlig feländring (NotFound till Ok) gjorde bara TM-BID-10 rött, återställt.

### TM-BID-11: Bud utan belopp

- **Teknik:** ekvivalensklass (saknat fält)
- **Testdata:** {} och helt utan body
- **Förväntat:** 400
- **Faktiskt 2026-11-29:** {} gav 201 med amount 0. FAIL.
- **Omkörning 2026-12-04:** {} ger 400, "Amount must be greater than zero." PASS. Helt utan body gav fortfarande 500 (samma bugg som TM-AUTH-10).
- **Omkörning 2026-12-10:** helt utan body ger 400 efter PR #42. PASS. Första försöket gav 500 eftersom API:et inte startats om efter merge (miljöfel).
- **Automatiserat som:** Postman "TM-BID-11 Bid without body returns 400" i post-bids (PR #46)

### TM-BID-12: Bud med text i stället för siffra

- **Teknik:** ekvivalensklass (fel datatyp)
- **Testdata:** {"amount": "abc"}
- **Förväntat:** 400
- **Faktiskt 2026-11-29:** 500, även utan inloggning. FAIL, samma bugg som Daniel C hittade (500 i stället för 400).
- **Omkörning 2026-12-15:** 400 Bad Request (ProblemDetails), både inloggad och utan inloggning. PASS. Testad mot dev (commit 9a83496) i miljön Development, där felet fanns förut. Rättad av PR #42 (samma orsak som AV-2).
- **Resultat:** PASS (2026-12-15)
- **Automatiserat som:** Postman, "TM-BID-12 Text instead of a number returns 400" (`postman/post-bids.postman_collection.json`)

### TM-BID-13: Bud utan inloggning

- **Teknik:** ekvivalensklass (ingen session)
- **Förutsättningar:** inte inloggad (cookien borttagen)
- **Testdata:** {"amount": 100}
- **Förväntat:** 401
- **Faktiskt:** 401, tom body
- **Resultat:** PASS
- **Automatiserat som:** Postman/Newman ("Disable cookie jar"), xUnit BidEndpointsTests

### TM-BID-14: Bud efter sluttid

- **Teknik:** gränsvärde på sluttiden (före sluttid godkänt, efter sluttid 400)
- **Förutsättningar:** auktion som slutar strax efter att den skapats
- **Steg:** skapa auktion, vänta tills sluttiden passerat, lägg bud {"amount": 500}
- **Förväntat:** 400, budet sparas inte
- **Faktiskt 2026-12-09:** 201, budet sparades. FAIL, BidRepository.Create kontrollerade inte end_time.
- **Omkörning 2026-12-10:** 400, "Auction has ended." PASS
- **Automatiserat som:** xUnit med TDD, `BidRules.ValidateNotEnded` (1 s efter, exakt på sluttiden, 1 s före), integrationstest (rött, sedan grönt), Postman (sluttid nu + 3 s och väntan 4 s). PR #39 och #41.

### TM-BID-15 till TM-BID-21

Se Del 9: Köp nu och beskrivning.

### TM-BID-22: Köp nu-bud under 5 % över högsta budet

- **Teknik:** gränsvärde (undantag från 5 %-regeln)
- **Testdata:** högsta bud 190, köp nu-pris 195, bud 195
- **Förväntat:** budet godkänns (beslut gruppmöte 2026-12-11)
- **Resultat:** PASS i enhetstester. 0 och negativt belopp nekas fortfarande.
- **Automatiserat som:** xUnit `TM_BID_22_Validate_BuyNowBelowFivePercent_ReturnsNull` och `TM_BID_22_Validate_BuyNowZeroOrNegative_ReturnsError` (PR #51). Postman, "TM-BID-22 Buy now bid less than 5% above the highest bid returns 201" (`postman/post-bids.postman_collection.json`)

### TM-BID-23: Första budet under startpriset

- **Teknik:** gränsvärdesanalys runt startpriset
- **Förutsättningar:** säljaren skapar en auktion med startAmount 100 och inga bud. En annan användare (budgivare) är inloggad, eftersom säljaren inte får buda (TM-BID-21).
- **Testdata:** första bud 50 och 99,99 (under), 100 (exakt startpris), 150 (över). När det redan finns bud gäller 5 %-regeln i stället.
- **Förväntat:** 50 och 99,99 → 400, "Bid must be at least the start amount.", budet sparas inte. 100 och 150 → 201.
- **Faktiskt 2026-12-15:** auktion 11 med startAmount 100, bud 50 → 201, budet sparades. FAIL, BidRepository.Create läste inte start_amount.
- **Omkörning 2026-12-15:** bud 50 → 400, "Bid must be at least the start amount." PASS
- **Automatiserat som:** xUnit med TDD, `BidRules.ValidateFirstBid` (`TM_BID_23_ValidateFirstBid_BelowStartAmount_ReturnsError` med 50 och 99,99, `..._AtOrAboveStartAmount_ReturnsNull` med 100 och 150, `..._WhenBidsExist_ReturnsNull`); integrationstest `TM_BID_23_Create_FirstBidBelowStartAmount_ReturnsErrorAndSavesNothing` (rött: budet sparades, sedan grönt); Postman "TM-BID-23 First bid below start amount returns 400" (post-bids). PR #76.

### TM-BID-24: Två bud samtidigt på samma auktion

- **Teknik:** samtidighet (två anrop på samma gång)
- **Förutsättningar:** pågående auktion utan bud, två olika köpare
- **Testdata:** båda köparna bjuder 110 samtidigt (`Task.WhenAll`), upprepat på 10 auktioner
- **Förväntat:** bara ett bud sparas. Det andra nekas med "Bid must be at least 5% higher than the highest bid."
- **Faktiskt före rättningen:** båda buden sparades. Lokalt mot API och databas sparades båda i 29 av 30 försök när de skickades samtidigt. Integrationstestet var rött 6 av 6 körningar. FAIL.
- **Orsak:** `BidRepository.Create` läste auktionen och högsta budet innan transaktionen startade, utan lås.
- **Rättning:** transaktionen startar först och auktionsraden läses med `SELECT ... FOR UPDATE`, så att ett andra bud väntar tills det första är sparat (PR #79, mergad 2026-12-16).
- **Resultat:** PASS (2026-12-16)
- **Automatiserat som:** xUnit-integrationstest `TM_BID_24_Create_TwoBidsAtTheSameTime_OnlyOneIsSaved` (PR #79). Testet committades rött före rättningen.

### TM-BID-25: Två Köp nu-bud samtidigt på samma auktion

- **Teknik:** samtidighet (två anrop på samma gång)
- **Förutsättningar:** pågående auktion med köp nu-pris 500, två olika köpare
- **Testdata:** båda köparna bjuder 500 samtidigt (`Task.WhenAll`), upprepat på 10 auktioner
- **Förväntat:** bara ett bud sparas och auktionen blir Sold. Den andra köparen får "Auction is not ongoing."
- **Faktiskt före rättningen:** bara ett bud sparades, men MySQL avbröt det andra köpet med "Deadlock found when trying to get lock". Det blev ett undantag, alltså 500 i API:t. FAIL.
- **Rättning:** samma som TM-BID-24 (PR #79). Det andra köpet väntar på låset och nekas sedan med ett vanligt felmeddelande.
- **Resultat:** PASS (2026-12-16). Rött 3 av 3 körningar utan rättningen, grönt med den.
- **Automatiserat som:** xUnit-integrationstest `TM_BID_25_Create_TwoBuyNowBidsAtTheSameTime_OnlyOneIsSaved` (PR #79)

---

# Del 6: PLATFORM

## PLATFORM (GET /api/platforms och plattform när man skapar auktion)

**Status:** pågår (Aythami), gren `feature/platform-id`. Läge 2026-12-12: TM-PLAT-01–04 automatiserade och gröna i CI (Unit, Integration och API Tests) på PR #50.

Kända gränser i koden: plattformarna läggs in av databasskripten (10 st). GET /api/platforms kräver ingen inloggning. `platformId` skickas i POST /api/auctions. `platform_id` är `NOT NULL` med en främmande nyckel till `platforms`.

Gemensamt: **Förutsättning** API:et körs lokalt (http://localhost:5000), databasen är skapad med `script.sql`.

### TM-PLAT-01: Lista alla plattformar

- **Teknik:** ekvivalensklass (giltigt anrop)
- **Förutsättningar:** databasen har plattformarna från skriptet
- **Testdata:** GET /api/platforms utan body
- **Förväntat:** 200 OK, en lista med `id` och `name` för alla 10 plattformar
- **Faktiskt:** 200 OK, 10 plattformar (2026-12-11)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_PLAT_01_GetAllPlatforms_ReturnsOk_WithPlatforms`, NSubstitute); integrationstest (`TM_PLAT_01_GetAll_PlatformsExist_ReturnsAllPlatforms`); Postman (`TM-PLAT-01-ListAllPlatforms` i postman/platforms.postman_collection.json, utan inloggning, PASS i CI 2026-12-12)

### TM-PLAT-02: Skapa auktion med giltig plattform

- **Teknik:** ekvivalensklass (giltig plattform)
- **Förutsättningar:** inloggad, plattformen finns
- **Testdata:** `platformId` från GET /api/platforms, namn "En gammal synt", sluttid om 1 dag
- **Förväntat:** 201 Created, auktionen sparas med `platform_id`
- **Faktiskt:** auktionen sparas (integrationstest)
- **Resultat:** PASS (integrationstest och Postman i CI, 2026-12-12)
- **Automatiserat som:** integrationstest (TM-AUC-10, uppdaterat med `platformId`); Postman (`TM-PLAT-02-CreateAuctionWithValidPlatform`, med `platformId` från TM-PLAT-01)

### TM-PLAT-03: Skapa auktion med saknad, noll eller negativ plattform

- **Teknik:** gränsvärde (1 giltig, 0 och −2 ogiltiga)
- **Förutsättningar:** inloggad
- **Testdata:** `platformId` saknas, 0, −2
- **Förväntat:** 400 Bad Request, ingen auktion sparas
- **Faktiskt:** 400 Bad Request och `Create` anropas inte, för 0 och −2 (endpointtest, 2026-12-12)
- **Resultat:** PASS (xUnit och Postman i CI, 2026-12-12)
- **Automatiserat som:** xUnit (`PlatformRulesTests` och `CreateAuction_ReturnsBadRequest_WhenPlatformIdIsZeroOrNegative` i AuctionEndpointsTests); Postman (`TM-PLAT-03-MissingPlatformId`, `-PlatformIdZero`, `-PlatformIdNegative`)

### TM-PLAT-04: Skapa auktion med plattform som inte finns

- **Teknik:** ekvivalensklass (ogiltigt men positivt id)
- **Förutsättningar:** inloggad
- **Testdata:** `platformId` = 999
- **Förväntat:** 400 Bad Request, ingen auktion sparas
- **Faktiskt:** 400 Bad Request och `Create` anropas inte (endpointtest), `Exists(999)` ger false mot testdatabasen (integrationstest), 2026-12-12
- **Resultat:** PASS (xUnit, integrationstest och Postman i CI, 2026-12-12)
- **Automatiserat som:** xUnit (`TM_PLAT_04_CreateAuction_ReturnsBadRequest_WhenPlatformIdNotExist`, NSubstitute); integrationstest (`TM_PLAT_04_GetPlatformId_PlatformsIdNotExist_ReturnsFalse` och `TM_PLAT_04_GetPlatformId_PlatformsIdExist_ReturnsTrue` i PlatformRepositoryTests); Postman (`TM-PLAT-04-PlatformDoesNotExist`)

**Vem:** Aythami

---

# Del 7: AUC (POST /api/auctions)

## AUC (POST /api/auctions)

**Status:** 31 testfall (TM-AUC-09–29, 39, 40 och 54–61). Manuell testning i Postman 2026-11-28–29 (Aldo): 16 PASS, 1 OBSERVATION, 4 FAIL. Efter ändringarna i PR #42 (Daniel), #47 och #54 är alla PASS. Omkörningen av TM-AUC-20, 23, 24 och 28 gjordes av Daniel med Newman i CI. PR #54 (max 7 dagar) är mergad 2026-12-12.

Regler i koden (AuctionEndpoints.cs): inloggning krävs och säljaren tas från sessionen. Namnet trimmas och ska vara 1–200 tecken. Sluttiden ska ligga i framtiden, högst 7 dagar fram. Startpriset är valfritt (1 kr om inget anges), minst 1 kr, högst 9999999999,99 och har högst två decimaler.

Gemensamt: **Förutsättning** API:et körs lokalt i Development, inloggad som anna@example.test (id 1) om inget annat står. **Steg** POST /api/auctions med testdatan som body. **Sluttid** de manuella testerna använde 2030-01-01T12:00:00Z, skrivs "giltig sluttid" nedan. Efter regeln om max 7 dagar använder de automatiska testerna nu + 1 dag. **Felmeddelande A** är "Name (1–200 characters) and a future endTime are required."

Postman-testerna finns i postman/create-auction.postman_collection.json och enhetstesterna i simple-auctions.Tests/Endpoints/AuctionEndpointsTests.cs.

### TM-AUC-09: Skapa auktion utan att vara inloggad

- **Teknik:** behörighet (nekad åtkomst)
- **Förutsättningar:** utloggad
- **Testdata:** name "En gammal synt", giltig sluttid
- **Förväntat:** 401 Unauthorized
- **Faktiskt:** 401 Unauthorized
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsUnauthorized_WhenNotLoggedIn`)

### TM-AUC-10: Skapa auktion med giltig data

- **Teknik:** ekvivalensklass (giltig indata)
- **Testdata:** name "En gammal synt", giltig sluttid
- **Förväntat:** 201 Created, sellerId = 1 från sessionen
- **Faktiskt:** 201, id 1, sellerId 1. Samma värden i databasen
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsCreated_WhenLoggedIn`); integrationstest (`TM_AUC_10_Create_SavesAuctionInDatabase`)

### TM-AUC-11: Tomt namn

- **Teknik:** ekvivalensklass (ogiltig indata) / gränsvärde (0 tecken)
- **Testdata:** name "", giltig sluttid
- **Förväntat:** 400 med felmeddelande A
- **Faktiskt:** 400 med felmeddelande A
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsBadRequest_WhenNameIsInvalid`)

### TM-AUC-12: Namn med bara mellanslag

- **Teknik:** ekvivalensklass (ogiltig indata: blanktecken)
- **Testdata:** name med 3 mellanslag, giltig sluttid
- **Förväntat:** 400 med felmeddelande A
- **Faktiskt:** 400 med felmeddelande A
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsBadRequest_WhenNameIsInvalid`)

### TM-AUC-13: Namn saknas

- **Teknik:** ekvivalensklass (saknat fält)
- **Testdata:** bara giltig sluttid
- **Förväntat:** 400 med felmeddelande A
- **Faktiskt:** 400 med felmeddelande A
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsBadRequest_WhenNameIsInvalid`)

### TM-AUC-14: Namn på exakt 200 tecken

- **Teknik:** gränsvärde (största tillåtna längd)
- **Testdata:** name "0123456789" × 20, giltig sluttid
- **Förväntat:** 201, hela namnet sparas
- **Faktiskt:** 201, id 3. LENGTH(name) = 200 i databasen
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsCreated_WhenNameIs200Chars`)

### TM-AUC-15: Namn på 201 tecken

- **Teknik:** gränsvärde (ett över största tillåtna)
- **Testdata:** name "0123456789" × 20 + "0", giltig sluttid
- **Förväntat:** 400 med felmeddelande A
- **Faktiskt:** 400 med felmeddelande A
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsBadRequest_WhenNameIs201Chars`)

### TM-AUC-16: Mellanslag runt namnet

- **Teknik:** ekvivalensklass (giltig indata med blanktecken runt)
- **Testdata:** name "  Gammal gitarr  ", giltig sluttid
- **Förväntat:** 201, namnet sparas utan mellanslag (13 tecken)
- **Faktiskt:** 201, id 4, "Gammal gitarr". LENGTH(name) = 13 i databasen
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_TrimsName_BeforeSaving`)

### TM-AUC-17: Sluttid i dåtid

- **Teknik:** ekvivalensklass (ogiltig indata: passerad tid)
- **Testdata:** name "Gammal gitarr", endTime 2020-01-01T12:00:00Z
- **Förväntat:** 400 med felmeddelande A
- **Faktiskt:** 400 med felmeddelande A
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsBadRequest_WhenEndTimeIsInvalid`)

### TM-AUC-18: Sluttid med offset (+01:00)

- **Teknik:** ekvivalensklass (giltigt format med offset)
- **Testdata:** name "Gammal gitarr", endTime 2030-01-01T12:00:00+01:00
- **Förväntat:** 201, sparas i UTC som 11:00
- **Faktiskt:** 201, id 5, 11:00 UTC i svaret och i databasen
- **Resultat:** PASS
- **Automatiserat som:** Postman

### TM-AUC-19: Sluttid utan tidszon

- **Teknik:** ekvivalensklass (tidsformat utan tidszon)
- **Testdata:** name "Gammal gitarr", endTime 2030-01-01T12:00:00
- **Förväntat:** först inte specificerat. Efter gruppens beslut 2026-12-11: 201 och tiden läses som UTC
- **Faktiskt:** 2026-11-29: sparades som 11:00 UTC, eftersom serverns lokala tidszon användes. Efter PR #47: läses som UTC
- **Resultat:** OBSERVATION, sedan PASS (2026-12-11)
- **Automatiserat som:** Postman; xUnit (`TM_AUC_19_Read_TimeWithoutTimezone_IsTreatedAsUtc`); integrationstest (`TM_AUC_19_PostAuction_EndTimeWithoutTimezone_IsTreatedAsUtc`)

### TM-AUC-20: Sluttid i ogiltigt format

- **Teknik:** ekvivalensklass (ogiltig indata: fel format)
- **Testdata:** name "Gammal gitarr", endTime "imorgon"
- **Förväntat:** 400 Bad Request
- **Faktiskt:** 500 före rättningen, 400 efter PR #42
- **Resultat:** FAIL, sedan PASS (2026-12-10)
- **Automatiserat som:** Postman; xUnit (`TM_AUC_20_Read_TextInsteadOfDate_ThrowsJsonException`)

### TM-AUC-21: Sluttid saknas

- **Teknik:** ekvivalensklass (saknat fält)
- **Testdata:** bara name "Gammal gitarr"
- **Förväntat:** 400 med felmeddelande A
- **Faktiskt:** 400 med felmeddelande A
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsBadRequest_WhenEndTimeIsInvalid`)

### TM-AUC-22: Försök att välja en annan säljare

- **Teknik:** säkerhetstest (extra fält i body)
- **Testdata:** name "Lurad auktion", giltig sluttid, sellerId 4
- **Förväntat:** 201, sellerId = 1 från sessionen, inte 4
- **Faktiskt:** 201, id 7, sellerId 1 i svaret och i databasen
- **Resultat:** PASS. Anmärkning: fältet ignoreras utan meddelande.
- **Automatiserat som:** Postman; xUnit (`CreateAuction_ReturnsCreated_WhenLoggedIn`)

### TM-AUC-23: Sluttid är null

- **Teknik:** ekvivalensklass (ogiltig indata: null)
- **Testdata:** name "Gammal gitarr", endTime null
- **Förväntat:** 400 Bad Request
- **Faktiskt:** 500 före rättningen, 400 efter PR #42
- **Resultat:** FAIL, sedan PASS (2026-12-10)
- **Automatiserat som:** Postman

### TM-AUC-24: Namn som tal

- **Teknik:** ekvivalensklass (ogiltig indata: fel datatyp)
- **Testdata:** name 123, giltig sluttid
- **Förväntat:** 400 Bad Request
- **Faktiskt:** 500 före rättningen, 400 efter PR #42
- **Resultat:** FAIL, sedan PASS (2026-12-10)
- **Automatiserat som:** Postman

### TM-AUC-25: Namn på exakt 1 tecken

- **Teknik:** gränsvärde (minsta tillåtna längd)
- **Testdata:** name "A", giltig sluttid
- **Förväntat:** 201, namnet sparas
- **Faktiskt:** 201, id 8. LENGTH(name) = 1 i databasen
- **Resultat:** PASS
- **Automatiserat som:** Postman

### TM-AUC-26: 200 tecken plus mellanslag runt

- **Teknik:** gränsvärde kombinerat med trimning
- **Testdata:** 2 mellanslag + 200 tecken + 2 mellanslag, giltig sluttid
- **Förväntat:** 201, sparas utan mellanslag med 200 tecken
- **Faktiskt:** 201, id 9. LENGTH(name) = 200 i databasen
- **Resultat:** PASS. Anmärkning: längden kontrolleras efter trimningen.
- **Automatiserat som:** Postman

### TM-AUC-27: Svenska bokstäver och specialtecken

- **Teknik:** ekvivalensklass (giltig text med specialtecken)
- **Testdata:** name "Åsas gamla gitarr; 'bästa' köpet -- öäå", giltig sluttid
- **Förväntat:** 201, namnet sparas exakt som det skickades
- **Faktiskt:** 201, id 10. Samma namn i svaret och i databasen
- **Resultat:** PASS. Anmärkning: visar inte fullt skydd mot SQL-injektion, bara att tecknen hanteras rätt.
- **Automatiserat som:** Postman

### TM-AUC-28: Trasig JSON

- **Teknik:** ekvivalensklass (ogiltig indata: fel JSON-syntax)
- **Testdata:** body utan avslutande }
- **Förväntat:** 400 Bad Request
- **Faktiskt:** 500 före rättningen, 400 efter PR #42
- **Resultat:** FAIL, sedan PASS (2026-12-10)
- **Automatiserat som:** Postman

### TM-AUC-29: Sluttid långt fram (år 9999)

- **Teknik:** ekvivalensklass (ogiltig indata: mer än 7 dagar fram)
- **Testdata:** name "Evighetsauktion", endTime 9999-12-31T12:00:00Z
- **Förväntat:** 2026-11-29: 201, ingen övre gräns fanns. Efter regeln om max 7 dagar: 400 med "endTime can be at most 7 days from now."
- **Faktiskt:** 201 (2026-11-29). 400 med rätt meddelande (2026-12-11, PR #54)
- **Resultat:** PASS i båda körningarna
- **Automatiserat som:** Postman

### TM-AUC-39: Sluttid 7 dagar och 1 minut fram

- **Teknik:** gränsvärde (precis över gränsen)
- **Förutsättningar:** enhetstest med NSubstitute, inloggad i sessionen
- **Testdata:** name "En gammal synt", endTime nu + 7 dagar + 1 minut
- **Förväntat:** 400 och inget sparas
- **Faktiskt:** 201 innan regeln fanns (rött test, TDD). 400 efter att regeln byggdes
- **Resultat:** PASS (2026-12-11, PR #54)
- **Automatiserat som:** xUnit (`CreateAuction_ReturnsBadRequest_WhenEndTimeIsMoreThan7Days`). Postman, "TM-AUC-39-EndTime7DaysAnd1Minute" (`postman/create-auction.postman_collection.json`)

### TM-AUC-40: Sluttid exakt 7 dagar fram

- **Teknik:** gränsvärde (största tillåtna)
- **Förutsättningar:** enhetstest med NSubstitute, inloggad i sessionen
- **Testdata:** name "En gammal synt", endTime nu + 7 dagar
- **Förväntat:** 201 och auktionen sparas en gång
- **Faktiskt:** 201, Create anropades en gång
- **Resultat:** PASS (2026-12-11, PR #54)
- **Automatiserat som:** xUnit (`CreateAuction_ReturnsCreated_WhenEndTimeIsExactly7Days`)

### TM-AUC-54–61: Startpris

Gemensamt: **Förutsättningar** för test mot API:et: inloggad, plattformen finns och sluttiden är nu + 1 dag. Regeltesterna (54, 55, 60, 61) anropar AuctionRules.ValidateStartAmount direkt. **Steg** POST /api/auctions med startAmount i body. Byggt med TDD i PR #73, kört 2026-12-15.

### TM-AUC-54: Startpris under 1 kr

- **Teknik:** gränsvärde (precis under minsta tillåtna)
- **Testdata:** -5, 0 och 0,99
- **Förväntat:** "Start amount must be at least 1."
- **Faktiskt:** rätt felmeddelande för alla tre
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`ValidateStartAmount_BelowOne_ReturnsError`)

### TM-AUC-55: Giltigt startpris

- **Teknik:** gränsvärde (minsta och största tillåtna) och ekvivalensklass
- **Testdata:** 1, 100 och 9999999999,99
- **Förväntat:** inget fel
- **Faktiskt:** inget fel för alla tre
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`ValidateStartAmount_OneOrMore_ReturnsNull`)

### TM-AUC-56: Startpris 0,99 till API:et

- **Teknik:** gränsvärde (precis under minsta tillåtna)
- **Testdata:** startAmount 0,99
- **Förväntat:** 400 med "Start amount must be at least 1.", inget sparas
- **Faktiskt:** 400 med rätt felmeddelande, Create anropades inte
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`TM_AUC_56_CreateAuction_ReturnsBadRequest_WhenStartAmountIsBelowOne`)

### TM-AUC-57: Startpriset skickas vidare till databaskoden

- **Teknik:** ekvivalensklass (giltig indata)
- **Testdata:** startAmount 100
- **Förväntat:** 201, och Create anropas en gång med 100
- **Faktiskt:** 201, Create anropades en gång med 100
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_57_CreateAuction_SendsStartAmountToRepository`)

### TM-AUC-58: Startpriset sparas i databasen

- **Teknik:** effektkontroll (API jämfört med databasen)
- **Testdata:** startAmount 100
- **Förväntat:** 201, och 100 sparas i databasen
- **Faktiskt:** först sparades inte startpriset (rött test, TDD). Efter ändringen: 201 och 100 i databasen
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_58_PostAuction_WithStartAmount_SavesItInDatabase`); Postman (kontrollerar 201)

### TM-AUC-59: Inget startpris anges

- **Teknik:** ekvivalensklass (saknat fält)
- **Testdata:** body utan startAmount
- **Förväntat:** 201, och 1 sparas i databasen
- **Faktiskt:** 201 och 1 i databasen
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_59_PostAuction_WithoutStartAmount_SavesOne`). Postman, "TM-AUC-59-WithoutStartAmountSavesOne" (`postman/create-auction.postman_collection.json`)

### TM-AUC-60: Startpris med tre decimaler

- **Teknik:** gränsvärde (en decimal över största tillåtna)
- **Testdata:** 1,001 och 99,999
- **Förväntat:** "Start amount must have at most two decimal places."
- **Faktiskt:** rätt felmeddelande för båda
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`ValidateStartAmount_MoreThanTwoDecimals_ReturnsError`). Postman, "TM-AUC-60-StartAmountThreeDecimals" (`postman/create-auction.postman_collection.json`)

### TM-AUC-61: Startpris för stort för databasen

- **Teknik:** gränsvärde (över största tillåtna)
- **Testdata:** 10000000000 och 99999999999
- **Förväntat:** "Start amount must be at most 9999999999.99."
- **Faktiskt:** rätt felmeddelande för båda
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`ValidateStartAmount_TooLargeForDatabase_ReturnsError`). Postman, "TM-AUC-61-StartAmountTooLarge" (`postman/create-auction.postman_collection.json`)

---

# Del 8: AUC (GET /api/auctions)

## AUC (GET /api/auctions)

**Status:** 16 testfall (TM-AUC-30–38 och 41–47). Manuell testning i Postman (Aldo): TM-AUC-30–38 den 2026-12-03 och TM-AUC-41–47 den 2026-12-14. 14 PASS, 2 OBSERVATION.

Regler i koden (AuctionRepository.cs): ingen inloggning krävs. Utan status visas bara pågående auktioner. Listan kan filtreras med status (Sold, Ended, Cancelled) och platformId, och sorteras med sort (endTime, price). Annars sorteras den på id. Okända värden ignoreras.

TM-AUC-30–38 testades innan filtrering och sortering fanns. Resultaten är kvar som de var då.

Gemensamt: **Förutsättning** API:et körs lokalt i Development, 11 auktioner i databasen (id 1–11) om inget annat står. **Steg** GET /api/auctions utan body.

Postman-testerna finns i postman/list-auctions.postman_collection.json. De skapar egen testdata i Setup.

### TM-AUC-30: Hämta listan utan inloggning

- **Teknik:** behörighet (åtkomst utan inloggning)
- **Förutsättningar:** utloggad
- **Testdata:** ingen
- **Förväntat:** 200 med en lista
- **Faktiskt:** 200, 11 auktioner
- **Resultat:** PASS
- **Automatiserat som:** Postman; xUnit (`GetAllAuctions_ReturnsOk_WithAuctions`)

### TM-AUC-31: Hämta listan som inloggad

- **Teknik:** behörighet (åtkomst som inloggad)
- **Förutsättningar:** inloggad som anna@example.test (id 1)
- **Testdata:** ingen
- **Förväntat:** 200 med samma lista som i TM-AUC-30
- **Faktiskt:** 200, samma 11 auktioner
- **Resultat:** PASS
- **Automatiserat som:** Postman

### TM-AUC-32: Listan stämmer med databasen

- **Teknik:** effektkontroll (API jämfört med databasen)
- **Steg:** 1. GET /api/auctions 2. SELECT COUNT(*) FROM auctions i DataGrip 3. Jämför
- **Testdata:** ingen
- **Förväntat:** samma antal i svaret som i databasen
- **Faktiskt:** 11 i svaret och 11 i databasen
- **Resultat:** PASS
- **Automatiserat som:** Postman (kontrollerar att auktionen från Setup finns i listan)

### TM-AUC-33: Ordningen i listan

- **Teknik:** utforskande test med varierad testdata
- **Förutsättningar:** auktionerna har olika namn och sluttider
- **Testdata:** ingen
- **Förväntat:** sorterat på id, lägst först
- **Faktiskt:** 200, ordning id 1–11
- **Resultat:** PASS. Avsiktlig feländring: ORDER BY id DESC gjorde testet rött, sedan återställt.
- **Automatiserat som:** Postman; integrationstest (`TM_AUC_33_ListAuctions_ReturnsAuctionsSortedById`)

### TM-AUC-34: Fälten i svaret

- **Teknik:** utforskande test
- **Testdata:** ingen
- **Förväntat:** inte specificerat om status ska visas. Enligt koden: id, name, endTime och sellerId
- **Faktiskt:** 200, varje auktion har id, name, endTime och sellerId. Ingen status
- **Resultat:** OBSERVATION. Användaren ser inte om en auktion är avslutad.
- **Automatiserat som:** Postman (`TM-AUC-34-FieldsInResponse`, kontrollerar exakt vilka fält som finns)
- **Uppdatering 2026-12-15:** description visas också (PR #70).
- **Uppdatering 2026-12-16:** status, plattform, startpris och köp nu-pris visas också (PR #82). Postman-testet kontrollerar nio fält. Observationen att status saknades är därmed löst.

### TM-AUC-35: Avslutad auktion i listan

- **Teknik:** ekvivalensklass (avslutad auktion)
- **Förutsättningar:** auktion 12 ("Avslutad testauktion") fick end_time 2020-01-01 med UPDATE i DataGrip
- **Testdata:** id 12
- **Förväntat:** inte specificerat om avslutade auktioner ska visas i listan. Enligt koden visas de
- **Faktiskt:** 200, auktion 12 visas i listan
- **Resultat:** OBSERVATION. Avslutade och pågående auktioner visas blandat.
- **Automatiserat som:** xUnit (`GetAllAuctions_ReturnsOk_WithEndedAuction`)
- **Uppdatering 2026-12-14:** avslutade auktioner visas inte längre utan filter, se TM-AUC-44 och 45.

### TM-AUC-36: Sortering som inte stöds

- **Teknik:** negativt test (okänd parameter)
- **Förutsättningar:** 12 auktioner i databasen
- **Steg:** GET /api/auctions?sort=name
- **Testdata:** sort=name
- **Förväntat:** 200, parametern ignoreras, sorterat på id
- **Faktiskt:** 200, ordning id 1–12
- **Resultat:** PASS. Anmärkning: inget felmeddelande om okända parametrar.
- **Automatiserat som:** Postman

### TM-AUC-37: Filtrering som inte stöds

- **Teknik:** negativt test (okänd parameter)
- **Förutsättningar:** 12 auktioner i databasen, varav id 12 är avslutad
- **Steg:** GET /api/auctions?status=active
- **Testdata:** status=active
- **Förväntat:** 200, parametern ignoreras och auktion 12 visas
- **Faktiskt:** 200, auktion 12 visas
- **Resultat:** PASS. Anmärkning: inget felmeddelande om okända parametrar.
- **Automatiserat som:** Postman
- **Uppdatering 2026-12-14:** active är fortfarande ett okänt värde och ignoreras, men nu visas bara pågående auktioner.

### TM-AUC-38: Specialtecken och långa namn

- **Teknik:** gränsvärde (200 tecken) och specialtecken
- **Testdata:** id 9 (200 tecken) och id 10 ("Åsas gamla gitarr; 'bästa' köpet -- öäå")
- **Förväntat:** 200, namnen visas exakt som i databasen
- **Faktiskt:** 200, båda namnen visas exakt
- **Resultat:** PASS
- **Automatiserat som:** Postman

## Sortering och filtrering (TM-AUC-41–47)

Gemensamt: **Förutsättning** API:et körs lokalt i Development, 24 auktioner i databasen (id 1–24): 1 och 2 är sålda, 3 är avslutad och 4–24 är pågående. **Facit** hämtades med SELECT i DataGrip och jämfördes med svaret i Postman.

### TM-AUC-41: Sortera på sluttid

- **Teknik:** effektkontroll (samma lista med och utan sortering)
- **Förutsättningar:** ny auktion 25 som slutar före alla andra pågående (2026-12-15 10:00 UTC)
- **Steg:** 1. GET /api/auctions?sort=endTime 2. GET /api/auctions 3. Jämför var auktion 25 ligger
- **Förväntat:** 25 först med sortering, sist utan
- **Faktiskt:** 200, 25 först och sedan 4. Utan sortering låg 25 sist
- **Resultat:** PASS
- **Automatiserat som:** Postman; integrationstest (`TM_AUC_41_ListAuctions_SortEndTime_ReturnsEndingSoonestFirst`)

### TM-AUC-42: Sortera på pris

- **Teknik:** effektkontroll (API jämfört med databasen)
- **Steg:** GET /api/auctions?sort=price
- **Testdata:** högsta bud: auktion 23 = 100 kr, auktion 22 = 200 kr, övriga pågående utan bud
- **Förväntat:** 23, 22 och sedan auktioner utan bud
- **Faktiskt:** 200, ordning 23, 22, 4 och så vidare
- **Resultat:** PASS. Anmärkning: priset visas inte i svaret.
- **Automatiserat som:** Postman; integrationstest (`TM_AUC_42_ListAuctions_SortPrice_ReturnsLowestPriceFirstAndNoBidsLast`)

### TM-AUC-43: Filtrera på sålda

- **Teknik:** ekvivalensklass (status Sold)
- **Steg:** GET /api/auctions?status=Sold
- **Förväntat:** bara 1 och 2
- **Faktiskt:** 200, bara 1 och 2
- **Resultat:** PASS
- **Automatiserat som:** Postman; integrationstest (`TM_AUC_43_ListAuctions_StatusSold_ReturnsOnlySoldAuctions`)

### TM-AUC-44: Utan status visas bara pågående

- **Teknik:** ekvivalensklass (status saknas)
- **Steg:** GET /api/auctions
- **Förväntat:** 4–24, inte 1, 2 eller 3
- **Faktiskt:** 200, först 4 och sist 24
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_44_ListAuctions_NoStatus_ReturnsOnlyOngoingAuctions`). Postman, "TM-AUC-44-NoStatusShowsOnlyOngoing" (`postman/list-auctions.postman_collection.json`)

### TM-AUC-45: Filtrera på avslutade och avbrutna

- **Teknik:** ekvivalensklass (status Ended och Cancelled)
- **Steg:** 1. GET /api/auctions?status=Ended 2. GET /api/auctions?status=Cancelled
- **Förväntat:** 1. bara auktion 3 2. tom lista
- **Faktiskt:** 1. 200, bara 3 2. 200, tom lista
- **Resultat:** PASS. Anmärkning: databasen hade ingen avbruten auktion. Att en avbruten auktion visas testas i integrationstestet.
- **Automatiserat som:** integrationstest (`TM_AUC_45_ListAuctions_StatusEndedOrCancelled_ReturnsOnlyThatStatus`). Postman, "TM-AUC-45 Cancelled auction is shown with status=Cancelled" (`postman/cancel-auction.postman_collection.json`)

### TM-AUC-46: Filtrera på plattform

- **Teknik:** ekvivalensklass (platformId)
- **Steg:** GET /api/auctions?platformId=4
- **Testdata:** platformId 4 = Game Boy. Auktion 3 (avslutad) och 24 (pågående) har den plattformen
- **Förväntat:** bara 24, eftersom bara pågående visas utan status
- **Faktiskt:** 200, bara 24
- **Resultat:** PASS. Anmärkning: plattformen visas inte i svaret.
- **Automatiserat som:** Postman; integrationstest (`TM_AUC_46_ListAuctions_PlatformId_ReturnsOnlyThatPlatform`)
- **Uppdatering 2026-12-16:** plattformen visas nu i svaret som platformId (PR #82).

### TM-AUC-47: Status, plattform och sortering tillsammans

- **Teknik:** kombination av parametrar
- **Steg:** GET /api/auctions?status=Sold&platformId=1&sort=price
- **Testdata:** platformId 1 = PlayStation 2. Högsta bud: auktion 2 = 100 kr, auktion 1 = 200 kr
- **Förväntat:** 2 och sedan 1, inga andra
- **Faktiskt:** 200, ordning 2, 1
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_47_ListAuctions_StatusPlatformAndSort_WorkTogether`)

---

# Del 9: Köp nu och beskrivning

Gemensamt: **Förutsättning** API:et körs lokalt (http://localhost:5000), databasen är skapad med `script.sql`.

## BID: Köp nu (POST /api/auctions/{id}/bids)

**Status:** klart (Aythami). PR #44 (regler) och PR #71 (i `BidRepository.Create`), mergade till dev. Läge 2026-12-15: alla gröna i CI.

Kända gränser i koden: Köp nu-pris kan sättas via POST /api/auctions sedan PR #75 (se TM-AUC-62–71 nedan). Integrationstesterna för Köp nu (TM-BID-15/16) sätter fortfarande `buy_now` direkt i testdatabasen. Fel från reglerna ger 400 Bad Request med `{ message }`.

### TM-BID-15: Bud på exakt Köp nu-priset säljer auktionen

- **Teknik:** gränsvärde (bud = Köp nu-pris)
- **Förutsättningar:** auktion som är Ongoing med `buy_now` = 500, budgivaren är inte säljaren
- **Testdata:** bud 500
- **Förväntat:** budet sparas och auktionen får status Sold
- **Faktiskt:** budet sparas, status Sold (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_BID_15_Create_BuyNowBid_SavesBidAndSetsAuctionSold`). Postman, "TM-BID-15 Bid exactly at the buy now price returns 201" och "TM-BID-15 Auction is Sold after the buy now bid" (`postman/post-bids.postman_collection.json`)

### TM-BID-16: Bud över Köp nu-priset sparas som Köp nu-priset

- **Teknik:** gränsvärde (bud > Köp nu-pris)
- **Förutsättningar:** auktion som är Ongoing med `buy_now` = 500
- **Testdata:** bud 600
- **Förväntat:** ett bud på 500 sparas och auktionen får status Sold
- **Faktiskt:** ett bud på 500 sparas, status Sold (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_BID_16_Create_BuyNowBidAboveBuyNowPrice_SavesBuyNowPrice`). Postman, "TM-BID-16 Bid above the buy now price is saved as the buy now price" (`postman/post-bids.postman_collection.json`)

### TM-BID-17: Vanligt bud behåller auktionen Ongoing

- **Teknik:** ekvivalensklass (auktion utan Köp nu)
- **Förutsättningar:** auktion som är Ongoing utan `buy_now`
- **Testdata:** bud 100
- **Förväntat:** budet sparas och auktionen är fortfarande Ongoing
- **Faktiskt:** budet sparas, status Ongoing (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_BID_17_Create_NormalBid_SavesBidAndKeepsAuctionOngoing`); Postman (`TM-BID-17 Normal bid keeps auction ongoing` i postman/post-bids.postman_collection.json, PASS i CI 2026-12-15)

### TM-BID-20: Bud på auktion som inte är Ongoing

- **Teknik:** ekvivalensklass (Ended, Sold, Cancelled ogiltiga)
- **Förutsättningar:** auktionens status är Ended, Sold eller Cancelled
- **Testdata:** bud 500
- **Förväntat:** 400 Bad Request, "Auction is not ongoing.", inget bud sparas
- **Faktiskt:** felmeddelandet för alla tre statusar (enhetstest), inget bud sparas på en Sold-auktion (integrationstest), 2026-12-15
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_BID_20_ValidateAuctionStatus_StatusNotOngoing_ReturnsError`, Ended/Cancelled/Sold); integrationstest (`TM_BID_20_Create_AuctionNotOngoing_ReturnsErrorAndSavesNothing`). Postman, "TM-BID-20 Bid on a sold auction returns 400" (`postman/post-bids.postman_collection.json`)
- ✅ 400 beslutat i gruppen 2026-12-15 (i stället för 409).

### TM-BID-21: Säljaren budar på sin egen auktion

- **Teknik:** ekvivalensklass (budgivare = säljare)
- **Förutsättningar:** inloggad som säljaren, auktionen är Ongoing
- **Testdata:** bud 500
- **Förväntat:** 400 Bad Request, "Sellers cannot bid on their own auction.", inget bud sparas
- **Faktiskt:** 400 och rätt felmeddelande, inget bud sparas (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_BID_21_ValidateNotSeller_BuyerIsSeller_ReturnsError`); integrationstest (`TM_BID_21_Create_SellerBidsOnOwnAuction_ReturnsErrorAndSavesNothing`); Postman (`TM-BID-21 Seller bids on own auction returns 400`, PASS i CI 2026-12-15)
- ✅ 400 beslutat i gruppen 2026-12-15 (i stället för 403).

## AUC: Beskrivning (POST /api/auctions och GET /api/auctions/{id})

**Status:** klart (Aythami). PR #69 (databas) och PR #70 (kod), mergade till dev 2026-12-15.

Kända gränser i koden: `description` är valfri, högst 2000 tecken, mellanslag runt tas bort innan längden kontrolleras.

### TM-AUC-48: Beskrivning med 2001 tecken

- **Teknik:** gränsvärde (2001, en över gränsen)
- **Förutsättningar:** inloggad
- **Testdata:** giltig auktion med `description` = 2001 tecken
- **Förväntat:** 400 Bad Request, "Description can be at most 2000 characters.", ingen auktion sparas
- **Faktiskt:** 400 och `Create` anropas inte (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_48_CreateAuction_ReturnsBadRequest_WhenDescriptionIs2001Chars`); Postman (`TM-AUC-48-Description2001Chars`)

### TM-AUC-49: Beskrivning med exakt 2000 tecken

- **Teknik:** gränsvärde (2000, på gränsen)
- **Förutsättningar:** inloggad
- **Testdata:** giltig auktion med `description` = 2000 tecken
- **Förväntat:** 201 Created, beskrivningen sparas hel
- **Faktiskt:** 201 och hela beskrivningen skickas till `Create` (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_49_CreateAuction_ReturnsCreated_WhenDescriptionIs2000Chars`); Postman (`TM-AUC-49-Description2000Chars`)

### TM-AUC-50: Beskrivning saknas

- **Teknik:** ekvivalensklass (valfritt fält utelämnat)
- **Förutsättningar:** inloggad
- **Testdata:** giltig auktion utan `description`
- **Förväntat:** 201 Created, `description` är null
- **Faktiskt:** 201, `Create` får null (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_50_CreateAuction_ReturnsCreated_WhenDescriptionIsMissing`); Postman (`TM-AUC-50-MissingDescription`)

### TM-AUC-51: Beskrivning sparas i databasen

- **Teknik:** ekvivalensklass (giltig beskrivning)
- **Förutsättningar:** användare och plattform finns i testdatabasen
- **Testdata:** "This is some description"
- **Förväntat:** auktionen sparas med beskrivningen (mellanslag runt borttagna)
- **Faktiskt:** beskrivningen läses tillbaka oförändrad (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_51_Create_SavesAuctionInDatabase_WhenDescriptionIsNotNull`); Postman (`TM-AUC-51-WithDescription`)

### TM-AUC-52: Auktion utan beskrivning sparas i databasen

- **Teknik:** ekvivalensklass (null)
- **Förutsättningar:** användare och plattform finns i testdatabasen
- **Testdata:** `description` = null
- **Förväntat:** auktionen sparas, beskrivningen är null
- **Faktiskt:** beskrivningen läses tillbaka som null (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_52_Create_SavesAuctionInDatabase_WhenDescriptionIsNull`)

### TM-AUC-53: GET visar beskrivningen

- **Teknik:** ekvivalensklass (auktion med beskrivning)
- **Förutsättningar:** en auktion med beskrivning finns
- **Testdata:** GET /api/auctions/{id}
- **Förväntat:** 200 OK, svaret innehåller `description`
- **Faktiskt:** 200 och rätt beskrivning (2026-12-15)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_53_GetAuctionById_ReturnsDescription`); Postman (`TM-AUC-53-GetByIdReturnsDescription`)

## AUC: Köp nu-pris och vinnare (POST /api/auctions och GET /api/auctions/{id})

**Status:** klart (Aythami). PR #75 (Köp nu-pris när en auktion skapas) och PR #77 (vinnare direkt efter Köp nu), mergade till dev 2026-12-15.

Kända gränser i koden: `buyNowAmount` är valfritt, minst startbeloppet, högst två decimaler och högst 9999999999.99. Fel ger 400 Bad Request med `{ message }`.

### TM-AUC-62: Köp nu-pris under startbeloppet

- **Teknik:** gränsvärde (under gränsen)
- **Förutsättningar:** startbelopp 100
- **Testdata:** Köp nu-pris 50 och 99.99
- **Förväntat:** fel "Buy now amount must be at least the start amount."
- **Faktiskt:** felmeddelandet för båda värdena (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`ValidateBuyNowAmount_BelowStartAmount_ReturnsError`, [Theory] 50 och 99.99)

### TM-AUC-63: Köp nu-pris lika med startbeloppet

- **Teknik:** gränsvärde (på gränsen)
- **Förutsättningar:** startbelopp 100
- **Testdata:** Köp nu-pris 100
- **Förväntat:** godkänt, inget fel
- **Faktiskt:** inget fel (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_63_ValidateBuyNowAmount_EqualStartAmount_ReturnsNull`). Postman, "TM-AUC-63-BuyNowEqualToStartAmount" (`postman/create-auction.postman_collection.json`)

### TM-AUC-64: Köp nu-pris med tre decimaler

- **Teknik:** ekvivalensklass (för många decimaler)
- **Förutsättningar:** startbelopp 100
- **Testdata:** Köp nu-pris 100.555
- **Förväntat:** fel "Buy now amount must have at most two decimal places."
- **Faktiskt:** felmeddelandet (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_64_ValidateBuyNowAmount_ThreeDecimals_ReturnsError`). Postman, "TM-AUC-64-BuyNowThreeDecimals" (`postman/create-auction.postman_collection.json`)

### TM-AUC-65: Köp nu-pris över maxbeloppet

- **Teknik:** gränsvärde (över max)
- **Förutsättningar:** startbelopp 100
- **Testdata:** Köp nu-pris 10000000000
- **Förväntat:** fel "Buy now amount must be at most 9999999999.99."
- **Faktiskt:** felmeddelandet (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_65_ValidateBuyNowAmount_TooLargeAmount_ReturnsError`). Postman, "TM-AUC-65-BuyNowTooLarge" (`postman/create-auction.postman_collection.json`)

### TM-AUC-66: Inget Köp nu-pris

- **Teknik:** ekvivalensklass (valfritt fält utelämnat)
- **Förutsättningar:** startbelopp 100
- **Testdata:** Köp nu-pris saknas (null)
- **Förväntat:** godkänt, inget fel
- **Faktiskt:** inget fel (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_66_ValidateBuyNowAmount_NoBuyNowAmount_ReturnsNull`)

### TM-AUC-67: POST med Köp nu-pris under startbeloppet

- **Teknik:** ekvivalensklass (ogiltigt Köp nu-pris via API:et)
- **Förutsättningar:** inloggad
- **Testdata:** startbelopp 100, Köp nu-pris 99.99
- **Förväntat:** 400 Bad Request, ingen auktion sparas
- **Faktiskt:** 400 och `Create` anropas inte (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_67_CreateAuction_ReturnsBadRequest_WhenBuyNowIsLessThanStartAmount`); Postman (`TM-AUC-67-BuyNowBelowStartAmount`)

### TM-AUC-68: Köp nu-priset skickas vidare

- **Teknik:** ekvivalensklass (giltigt Köp nu-pris)
- **Förutsättningar:** inloggad
- **Testdata:** startbelopp 100, Köp nu-pris 150
- **Förväntat:** 201 Created, `Create` får Köp nu-priset 150
- **Faktiskt:** 201 och `Create` anropas med 150 (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_68_CreateAuction_SendsBuyNowAmountToRepository`)

### TM-AUC-69: Köp nu-pris sparas i databasen

- **Teknik:** ekvivalensklass (giltigt Köp nu-pris)
- **Förutsättningar:** inloggad, användare och plattform finns i testdatabasen
- **Testdata:** POST /api/auctions med Köp nu-pris
- **Förväntat:** 201 Created, Köp nu-priset finns i databasen
- **Faktiskt:** 201 och Köp nu-priset läses tillbaka från databasen (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_69_PostAuction_WithBuyNowAmount_SavesItInDatabase`); Postman (`TM-AUC-69-WithBuyNowAmount`)

### TM-AUC-70: Auktion utan Köp nu-pris sparas som NULL

- **Teknik:** ekvivalensklass (null)
- **Förutsättningar:** inloggad, användare och plattform finns i testdatabasen
- **Testdata:** POST /api/auctions utan Köp nu-pris
- **Förväntat:** 201 Created, `buy_now` är NULL i databasen
- **Faktiskt:** 201 och `buy_now` är NULL (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_70_PostAuction_WithoutBuyNowAmount_SavesNull`). Postman, "TM-AUC-70-WithoutBuyNowSavesNull" (`postman/create-auction.postman_collection.json`)

### TM-AUC-71: Vinnaren visas direkt efter Köp nu

- **Teknik:** ekvivalensklass (status Sold + sluttiden inte passerad)
- **Förutsättningar:** auktion som har sålts med Köp nu, sluttiden är i framtiden
- **Steg:** GET /api/auctions/{id}
- **Förväntat:** `ended` är true och köparen visas som `winnerId`
- **Faktiskt:** `ended` true och rätt `winnerId` (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** xUnit (`TM_AUC_71_SoldAuctionBeforeEndTime_HasWinner`). Postman, "TM-AUC-71-WinnerShownDirectlyAfterBuyNow" (`postman/ShowAuctionWithBidsAndResults.postman_collection.json`)

## AUC: Visa startbelopp, Köp nu, plattform och status (GET /api/auctions och GET /api/auctions/{id})

**Status:** klart (Aythami). PR #82, mergad till dev 2026-12-16. Release till main: PR #83 stängdes utan merge, så ändringen finns bara på dev än så länge.

Kända gränser i koden: värdena sparades redan i databasen, men SELECT-frågorna i `AuctionRepository` läste aldrig ut dem. `GET /api/auctions/{id}` bygger sitt eget svar, så fälten lades till där också. Testerna använder belopp med decimaler, så de fångar om `start_amount` läses som heltal.

### TM-AUC-72: GetById returnerar de nya fälten

- **Teknik:** ekvivalensklass (auktion med Köp nu-pris)
- **Förutsättningar:** användare och plattform finns i testdatabasen
- **Testdata:** startbelopp 200.50, Köp nu-pris 900.50
- **Förväntat:** startbelopp, Köp nu-pris, plattform och status Ongoing läses tillbaka
- **Faktiskt:** alla fyra värdena läses tillbaka (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_72_GetById_ReturnsStartAmountBuyNowPlatformAndStatus`)

### TM-AUC-73: GetAll returnerar de nya fälten, utan Köp nu-pris

- **Teknik:** ekvivalensklass (null)
- **Förutsättningar:** användare och plattform finns i testdatabasen
- **Testdata:** startbelopp 50, inget Köp nu-pris
- **Förväntat:** startbelopp 50, Köp nu-pris null, rätt plattform och status Ongoing
- **Faktiskt:** värdena stämmer, Köp nu-pris är null (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_73_GetAll_ReturnsStartAmountBuyNowPlatformAndStatus`)

### TM-AUC-74: GetByBidder returnerar de nya fälten

- **Teknik:** ekvivalensklass (auktion som användaren har budat på)
- **Förutsättningar:** en säljare, en budgivare och ett bud på 150
- **Testdata:** startbelopp 120.75, Köp nu-pris 500.25
- **Förväntat:** auktionen kommer tillbaka med startbelopp, Köp nu-pris, plattform och status Ongoing
- **Faktiskt:** alla värden stämmer (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_AUC_74_GetByBidder_ReturnsStartAmountBuyNowPlatformAndStatus`)

### TM-AUC-75: GET /api/auctions/{id} visar startbelopp, Köp nu och plattform

- **Teknik:** ekvivalensklass (auktion med alla fält satta)
- **Förutsättningar:** auktion med startbelopp 199.50, Köp nu-pris 500.25 och plattform 2
- **Steg:** GET /api/auctions/{id}
- **Förväntat:** svaret innehåller `startAmount`, `buyNow` och `platformId`
- **Faktiskt före fix:** fälten saknades i svaret. FAIL
- **Omkörning 2026-12-16:** alla tre fälten med rätt värden. PASS
- **Automatiserat som:** xUnit (`TM_AUC_75_GetAuctionById_ReturnsStartAmountBuyNowAndPlatformId`); Postman-demo (skapa och hämta auktion, 10/10 PASS lokalt 2026-12-16)

## MYAUC: Plattform, beskrivning och Köp nu i mina auktioner (GET /api/auctions/my-auctions)

**Status:** pågår (Aythami). PR #86 väntar på granskning. TM-MYAUC-01–06 står i del 4 (Mina sidor).

### TM-MYAUC-07: Mina auktioner visar plattform, beskrivning och Köp nu

- **Teknik:** ekvivalensklass (alla fält satta)
- **Förutsättningar:** säljaren har en auktion med plattform, beskrivning och Köp nu-pris 500.25
- **Förväntat:** `GetBySeller` ger samma plattform, beskrivning och Köp nu-pris
- **Faktiskt:** rätt värden (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_MYAUC_07_GetBySeller_ReturnsPlatformDescriptionAndBuyNow`); xUnit (`TM_MYAUC_02` kontrollerar alla fält i svaret)

### TM-MYAUC-08: Utan beskrivning och Köp nu

- **Teknik:** ekvivalensklass (null)
- **Förutsättningar:** säljaren har en auktion utan beskrivning och Köp nu-pris
- **Förväntat:** plattformen visas, beskrivning och Köp nu-pris är null
- **Faktiskt:** som förväntat (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** integrationstest (`TM_MYAUC_08_GetBySeller_WithoutDescriptionAndBuyNow_ReturnsNull`). Postman, "TM-MYAUC-08 Utan beskrivning och Köp nu visas null" (`postman/my-pages.postman_collection.json`)

### TM-MYAUC-09: API:et visar fälten

- **Teknik:** ekvivalensklass (via API:et)
- **Steg:** skapa auktion med plattform, beskrivning och Köp nu, GET /api/auctions/my-auctions
- **Förväntat:** 200 OK, auktionen har `platformId`, `description` och `buyNow`
- **Faktiskt:** rätt värden (2026-12-16)
- **Resultat:** PASS
- **Automatiserat som:** Postman (`my-pages`, 13/13 PASS lokalt)

**Vem:** Aythami

---

# Del 10: ADM (POST /api/auctions/{id}/cancel)

**Status:** testmanus skrivet 2026-12-13, byggt med TDD och mergat i PR #66 (2026-12-15) (Danial). 8 testfall, alla PASS.

Bygger på [BESLUT] 2026-12-09: admin = `is_admin` på användaren, avbruten = status `Cancelled`, ingenting raderas, buden sparas, säljaren får inte avbryta sin egen auktion. Admin-kontot finns i `seed-admin.sql` (Aythamis #57), lokalt och i CI (#65).

Kända gränser i koden (AuctionEndpoints.CancelAuctionAsync): kontrollordning 401 → 403 → 404 → 400, så att den som saknar behörighet aldrig får veta om auktionen finns. `Cancel` kontrollerar och ändrar i ett steg (`UPDATE ... WHERE status = 'Ongoing'`), så att två admins inte kan avbryta samtidigt.

Gemensamt: **Förutsättning** API:et körs lokalt, en säljare har skapat en pågående auktion. **Steg** POST /api/auctions/{id}/cancel utan body.

### TM-ADM-01: Inte inloggad

- **Teknik:** ekvivalensklass (ingen session)
- **Förutsättningar:** inte inloggad
- **Testdata:** befintlig auktion
- **Förväntat:** 401, ingenting ändras
- **Faktiskt:** 401
- **Resultat:** PASS
- **Automatiserat som:** xUnit `TM_ADM_01_NotLoggedIn_ReturnsUnauthorized` (TDD, rött → grönt). Postman, "TM-ADM-01 Not logged in returns 401" (`postman/cancel-auction.postman_collection.json`)

### TM-ADM-02: Inloggad vanlig användare

- **Teknik:** ekvivalensklass (inloggad, inte admin)
- **Förutsättningar:** inloggad användare med `is_admin = false`
- **Testdata:** befintlig auktion
- **Förväntat:** 403, `{ "message": "Only admins can cancel auctions." }`, ingenting ändras
- **Faktiskt:** 403 med meddelandet (meddelandet lades till efter granskningen av #66)
- **Resultat:** PASS
- **Automatiserat som:** xUnit `TM_ADM_02_LoggedInNotAdmin_ReturnsForbidden` (TDD); integrationstest `TM_ADM_02_IsAdmin_ReturnsValueFromDatabase` (true/false)

### TM-ADM-03: Säljaren avbryter sin egen auktion

- **Teknik:** ekvivalensklass (säljaren, inte admin)
- **Förutsättningar:** inloggad som säljaren som skapade auktionen
- **Testdata:** säljarens egen auktion
- **Förväntat:** 403 (beslut 2026-12-09)
- **Faktiskt:** 403
- **Resultat:** PASS
- **Automatiserat som:** Postman/Newman "TM-ADM-03 Seller cancels own auction returns 403" (cancel-auction)

### TM-ADM-04: Admin avbryter pågående auktion

- **Teknik:** ekvivalensklass (admin, auktion Ongoing)
- **Förutsättningar:** inloggad som admin
- **Testdata:** auktion med status Ongoing
- **Förväntat:** 200, status blir Cancelled
- **Faktiskt:** 200, status Cancelled i databasen
- **Resultat:** PASS
- **Automatiserat som:** xUnit `TM_ADM_04_AdminCancelsOngoingAuction_ReturnsOk` (skyddstest, grönt direkt); integrationstest `TM_ADM_04_Cancel_OngoingAuction_SetsStatusCancelled`; Postman "TM-ADM-04 Admin cancels auction returns 200"

### TM-ADM-05: Auktionen finns inte

- **Teknik:** ekvivalensklass (auktions-id som inte finns)
- **Förutsättningar:** inloggad som admin
- **Testdata:** auktion 999999
- **Förväntat:** 404
- **Faktiskt:** 404
- **Resultat:** PASS
- **Automatiserat som:** xUnit `TM_ADM_05_AuctionNotFound_ReturnsNotFound` (TDD); Postman "TM-ADM-05 Auction not found returns 404"

### TM-ADM-06: Auktionen pågår inte

- **Teknik:** ekvivalensklass (status Ended, Sold eller Cancelled)
- **Förutsättningar:** inloggad som admin
- **Testdata:** auktion som redan är Cancelled (Postman); Ended, Sold och Cancelled (integrationstest)
- **Förväntat:** 400, `{ "message": "Auction is not ongoing." }`, status oförändrad
- **Faktiskt:** 400 med meddelandet. Manuellt: TM-ADM-04 skickad en gång till gav 400, och databasen visade att auktionen redan var Cancelled.
- **Resultat:** PASS
- **Automatiserat som:** xUnit `TM_ADM_06_AuctionNotOngoing_ReturnsBadRequest` (TDD); integrationstest `TM_ADM_06_Cancel_NotOngoingAuction_ReturnsFalseAndKeepsStatus` ([Theory] Ended/Sold/Cancelled); Postman "TM-ADM-06 Cancel already cancelled returns 400"

### TM-ADM-07: Buden finns kvar efter avbrytning

- **Teknik:** ekvivalensklass (avbruten auktion med bud)
- **Förutsättningar:** auktion med två bud
- **Testdata:** bud 100 och 200
- **Förväntat:** avbrytningen lyckas och båda buden finns kvar (ingenting raderas)
- **Faktiskt:** 2 bud kvar efter Cancel
- **Resultat:** PASS
- **Automatiserat som:** integrationstest `TM_ADM_07_Cancel_KeepsBidsOnAuction` (skyddstest, grönt direkt)

### TM-ADM-08: Avbruten auktion efter sluttiden har ingen vinnare

- **Teknik:** ekvivalensklass (status Cancelled + sluttiden passerad)
- **Förutsättningar:** avbruten auktion med bud, sluttiden har passerat
- **Steg:** GET /api/auctions/{id}
- **Förväntat:** `winnerId` är null och `status` är Cancelled
- **Faktiskt före fix (granskning av #66, 2026-12-14):** budgivaren visades som vinnare. FAIL, endpointen tittade bara på sluttiden.
- **Omkörning 2026-12-15:** `winnerId` null, `status` Cancelled. PASS
- **Automatiserat som:** xUnit `TM_ADM_08_CancelledAuctionAfterEndTime_HasNoWinner` (TDD, rött → grönt); integrationstest `TM_ADM_08_GetStatus_ReturnsStatusFromDatabase` (Ongoing/Cancelled)

**Vem:** Danial
