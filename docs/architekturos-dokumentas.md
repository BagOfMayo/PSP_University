# Architektūros dokumentas

**Projektas**  Sąskaitų kainodaros variklis – daugiaklientė (SaaS) sistema smulkiajam verslui ir laisvai samdomiems specialistams. Kiekviena organizacija (nuomininkas) turi savo kainoraštį, nuolaidų taisykles ir PVM tarifą. Sistema iš paslaugų eilučių su trukme apskaičiuoja sąskaitos sumą su išsamia išklotine (kurios nuolaidos pritaikytos, kurios ne ir kodėl), išsaugo sąskaitas ir neleidžia vienai organizacijai matyti kitos duomenų.

Technologijos: C# / .NET 10, ASP.NET Core API, SQLite, xUnit, JWT prisijungimas, Docker.

## Projektavimas galutinėje sistemoje

**Naudotojo veiksmas**  Studio A buhalteris (`accountant-a`) prisijungia ir išsaugo **pirmąją** užsakovo `client-a-01` sąskaitą, kai Studio A administratorius nustatymuose yra įjungęs 7 % pirmojo užsakymo nuolaidą (`firstOrderRate = 0.07`). Įvestis – `POST /api/invoices` su JWT žetonu:

```json
{ "clientId": "client-a-01", "invoiceDate": "2026-11-10",
  "lines": [ { "serviceCode": "DEV", "minutes": 60 } ] }
```

Rezultatas – `201 Created`: tarpinė suma 50.00, nuolaida `FIRST_ORDER` 3.50, be PVM 46.50, PVM 9.76, iš viso **56.26**. Antroji to paties užsakovo sąskaita jau be nuolaidos: **60.50**. Šiame veiksme pagrindinis modulis (`PricingEngine`) dirba kartu su III etapo sprendimais: nuomininkas imamas iš prisijungimo žetono, nuolaidos dydis – iš nuomininko konfigūracijos, o nauja taisyklė prijungta nekeičiant variklio.

### Sistemos schema

```mermaid
flowchart LR
    N["Buhalteris<br/>(naršyklė arba requests.http)"] -->|"POST /api/auth/login<br/>vardas + slaptažodis"| AU["AuthController<br/>+ AuthService"]
    AU -->|"JWT: name, tenant_id=studio-a, role"| N
    N -->|"POST /api/invoices<br/>Bearer JWT + JSON eilutės"| JW["JWT tarpinė programinė įranga<br/>parašo ir galiojimo patikra"]
    JW --> C["InvoicesController.Save<br/>CurrentUser.Tenant(User) -> TenantContext"]
    C -->|"TenantContext + QuoteRequest"| S["InvoiceService.Save / BuildInput"]
    S -->|"WHERE tenant_id = studio-a"| D[("SQLite<br/>tenants, clients, services,<br/>coupons, invoices")]
    D -->|"TenantSettings (firstOrderRate 0.07),<br/>Client, įkainis 50 €/val.,<br/>išrašytų sąskaitų skaičius = 0"| S
    S -->|"PricingInput (IsFirstOrder = true)"| E["PricingEngine.Calculate<br/>R1 apvalinimas -> taisyklės pagal prioritetą<br/>-> R3 geriausia grupėje -> R4 riba -> R6 PVM"]
    E -->|"IDiscountRule sąrašas"| R["Volume · Loyalty · Coupon ·<br/>FirstOrderDiscountRule"]
    E -->|"PricingResult (56.26)"| S
    S -->|"Invoice su tenant_id iš konteksto"| D
    S --> C
    C -->|"201 + sąskaita"| N
```

Sprendimą lemianti taisyklė taikoma dviejose vietose: `InvoiceService.BuildInput` nustato `IsFirstOrder` (ar užsakovas dar neturi išrašytų sąskaitų), o `FirstOrderDiscountRule.Evaluate` nusprendžia nuolaidą ir jos dydį pagal nuomininko `FirstOrderRate`. Asmeninių nuolaidų grupėje (lojalumas, kuponas, pirmas užsakymas) variklis palieka didžiausią.

| Komponentas schemoje | Atsakomybė šiame scenarijuje | Vieta galutiniame kode |
| --- | --- | --- |
| Demonstracinis puslapis | Surenka formą į tą patį JSON, siunčia su žetonu, parodo išklotinę. Logikos neturi. | `src/Pricing.Api/wwwroot/app.js` – `login`, `saveInvoice`, `showResult` |
| Prisijungimas | Patikrina slaptažodžio PBKDF2 maišą ir išduoda pasirašytą JWT su `tenant_id` ir `role` | `AuthController.Login`, `Application/AuthService.Login`, `Api/Auth/TokenIssuer.Issue` |
| JWT tikrinimas | Kiekvienai užklausai tikrina parašą, išdavėją, auditoriją ir galiojimą; be žetono – 401 | `Program.cs` – `AddJwtBearer(ConfigureJwtBearer)`, `Api/Auth/JwtSettings.CreateValidationParameters` |
| Valdiklis | Nuomininką ima **tik iš žetono**, ne iš užklausos turinio; klaidas paverčia HTTP kodais | `InvoicesController.Save`, `Api/Auth/CurrentUser.Tenant`, `Errors/ApiExceptionFilterAttribute` |
| Taikomasis servisas | Įkelia nuomininko nustatymus, užsakovą, įkainius ir kuponą; nustato `IsFirstOrder`; iškviečia variklį; išsaugo sąskaitą | `Application/InvoiceService.Save`, `BuildInput` |
| Saugyklos | Kiekviena SQL užklausa filtruoja `tenant_id`; sąskaita ieškoma pagal `id` **ir** `tenant_id` | `Infrastructure/SqlitePricingDataRepository`, `SqliteInvoiceRepository.CountIssuedForClient`, `Add` |
| Kainodaros variklis | Apvalina laiką, taiko taisykles pagal prioritetą, grupėje palieka didžiausią, taiko bendrą ribą, skaičiuoja PVM | `Domain/PricingEngine.Calculate`, `ApplyBestInGroup`, `ApplyDiscountCap` |
| Nauja taisyklė | Jei pirmas užsakymas ir tarifas > 0 – 7 % nuo sumos po ankstesnių nuolaidų | `Domain/Discounts/FirstOrderDiscountRule.Evaluate` |
| Kompozicijos šaknis | Sukuria taisyklių sąrašą ir variklį, registruoja priklausomybes | `src/Pricing.Api/Program.cs` |

**Pasirinkimas ir jo pagrindimas**  Pagrindinis sprendimas – kiekviena nuolaida yra atskira klasė, įgyvendinanti `IDiscountRule` (`Code`, `Priority`, `Group`, `Evaluate`), o `PricingEngine` gauna taisyklių sąrašą per konstruktorių (`src/Pricing.Domain/PricingEngine.cs`, `src/Pricing.Domain/Discounts/IDiscountRule.cs`). Variklis nežino konkrečių taisyklių: jis jas surikiuoja pagal `Priority`, taisykles be grupės taiko visas, o kiekvienoje grupėje palieka didžiausią naudą duodančią (`ApplyBestInGroup`). Tai **atvirumo / uždarumo principas** (OCP) ir **priklausomybių inversija** (DIP): nauja taisyklė pridedama nauja klase ir viena eilute `Program.cs`, o variklis ir esamos taisyklės nekeičiami. Be šio sprendimo kiekviena nauja nuolaida reikštų naują `if` šaką bendrame skaičiavimo metode ir riziką sugadinti esamus skaičiavimus. III etape tai patikrinta realiai: `FirstOrderDiscountRule` pridėta nepakeitus nė vieno esamo taisyklės failo ir `PricingEngine` (žr. kokybės atributą).

Antras sprendimas – `TenantContext` yra privalomas kiekvieno serviso ir saugyklos metodo parametras, o API jį sukuria tik iš patikrinto žetono (`CurrentUser.Tenant`). Taip nuomininko neįmanoma „pamiršti“ perduoti, o užklausos turinys jo pakeisti negali. Sąmoningai paprasta konstrukcija: taisyklių sąrašas kuriamas rankiniu būdu `Program.cs`, be refleksijos ar automatinio skenavimo, kad būtų aišku, kurios taisyklės aktyvios ir kokia tvarka.

**Nedidelis pakeitimas ir testas**  Tarkime, pirmojo užsakymo nuolaida turi būti taikoma tik tada, kai tarpinė suma yra bent 100 €. Keisčiau tik `FirstOrderDiscountRule.Evaluate` – pridėčiau sąlygą `if (context.Subtotal < 100m) return null;` (ribą būtų galima perkelti ir į `TenantSettings`). Testas (`tests/Pricing.Tests/Domain/FirstOrderDiscountRuleTests.cs`): pirmas užsakymas, tarifas 0.07, PVM 21 %:
- DEV 60 min (tarpinė 50.00) -> `FIRST_ORDER` netaikoma, iš viso **60.50**;
- DEV 120 min (tarpinė 100.00, riba įskaitoma) -> nuolaida 7.00, be PVM 93.00, PVM 19.53, iš viso **112.53**.

Esami testai turi likti žali, nes kitų taisyklių ir variklio pakeitimas neliečia.

> Per gynimą paleidžiami visi testai (`dotnet test`, 61 testas). II etapo testai (`PricingEngineTests`, `DiscountRulesTests`, `DiscountCombinationTests`, `MoneyTests`, `TenantIsolationTests`, `InvoiceServiceTests`) liko nepakeisti ir rodo, kad pagrindinė funkcija tebeveikia. Aprašytą sprendimą tiesiogiai tikrina `Domain/FirstOrderDiscountRuleTests` (taisyklė variklyje) ir `Application/FirstOrderFlowTests` (visas kelias per DB: pirma sąskaita 56.26, antra 60.50, Studio B nepaveikta).

## Pagrindinis kokybės atributas

**Atributas ir įgyvendintas sprendimas**  **Palaikomumas** (plečiamumas) – naują nuolaidos taisyklę galima pridėti nekeičiant esamų taisyklių ir `PricingEngine`. Tai svarbu sistemą prižiūrinčiam programuotojui: kainodaros taisyklės yra dažniausiai keičiama verslo dalis, o klaida bendrame skaičiavimo kode pakeistų visų nuomininkų sąskaitų sumas. Sprendimas – `IDiscountRule` sąsaja su prioritetu ir nesuderinamumo grupe; variklis taisykles gauna sąrašu ir grupėje parenka didžiausią (žr. ankstesnį skyrių).

**Pakartojamas bandymas**  Kaip numatyta I etape, pridėta 7 % pirmojo užsakymo nuolaida, skaičiuojama po apimties nuolaidos ir priklausanti tai pačiai grupei kaip lojalumas ir kuponas (`DiscountGroups.Personal`). Darbas atliktas atskiroje šakoje `feature/first-order-discount` (komitas `520c203`), vėliau sujungtas su `main`.
- Aplinka: .NET SDK 10, repozitorijos šaknis. Pradiniai duomenys – `SeedData.cs` (Studio A: DEV 50 €/val., PVM 21 %); pirmojo užsakymo tarifas pagal nutylėjimą 0, todėl esami scenarijai nepasikeičia.
- Žingsniai:
  1. `git diff --stat c9019d1 520c203` – kurie failai pakeisti (išsaugota: [`docs/irodymai/kokybes-atributas-diff.txt`](irodymai/kokybes-atributas-diff.txt)).
  2. `git diff --stat c9019d1 520c203 -- src/Pricing.Domain/PricingEngine.cs src/Pricing.Domain/Discounts/ tests/Pricing.Tests/Domain/PricingEngineTests.cs tests/Pricing.Tests/Domain/DiscountRulesTests.cs` – rodo tik naują `FirstOrderDiscountRule.cs`.
  3. `dotnet test` – visi testai (išvestis: [`docs/irodymai/testai.txt`](irodymai/testai.txt)).
  4. Gyvai: `requests.http` užklausos 22–27 arba demonstracinis puslapis (įjungti 7 % -> pirma sąskaita 56.26 -> antra 60.50 -> Studio B 552.00).

| Sėkmės kriterijus | Faktinis rezultatas | Išvada ir įrodymas |
| --- | --- | --- |
| Nepakeistas nė vienas esamų taisyklių failas ir `PricingEngine` | Pakeista 16 failų (+297/−6). `VolumeDiscountRule`, `LoyaltyDiscountRule`, `CouponDiscountRule`, `IDiscountRule`, `PricingEngine` – 0 eilučių pakeitimų. Kiti pakeitimai – naujų duomenų tiekimas taisyklei: `TenantSettings.FirstOrderRate`, `PricingInput.IsFirstOrder`, DB stulpelis, saugyklos užklausa, nustatymų servisas, viena eilutė `Program.cs` | **Pasiekta.** `docs/irodymai/kokybes-atributas-diff.txt` |
| Visi anksčiau parašyti testai praeina be pakeitimų | Ankstesnių testų failai ir `TestData` nepakeisti (diff tuščias); visi praeina | **Pasiekta.** Tas pats diff failas; `docs/irodymai/testai.txt` |
| Naujai taisyklei 3–5 testai | 5 testai: pirmas užsakymas gauna 7 % (56.26), ne pirmas – negauna (60.50), konfliktas su lojalumu – laimi didesnė (534.52), konfliktas su kuponu – laimi kuponas (488.54), visas kelias per DB (`FirstOrderFlowTests`) | **Pasiekta.** `tests/Pricing.Tests/Domain/FirstOrderDiscountRuleTests.cs`, `Application/FirstOrderFlowTests.cs` |

Pastebėtas apribojimas (atitinka I etape numatytą „sprendimo kainą“): pačios taisyklės pridėjimas buvo izoliuotas, bet jai reikėjo **naujų įvesties duomenų** (ar užsakymas pirmas, koks tarifas), todėl teko praplėsti modelius ir saugyklas. Variklio ir esamų taisyklių tai nepalietė.

## SaaS veikimas ir paleidimas

**Prisijungimas ir klientų izoliacija**  Visi valdikliai pažymėti `[Authorize]` – be galiojančio JWT grąžinama 401. Nuomininkas imamas tik iš žetono teiginio `tenant_id` (`Api/Auth/CurrentUser.Tenant`), užklausoje jo nurodyti negalima. Teisę skaityti ir keisti įrašą lemia saugyklos: kiekviena SQL užklausa turi `WHERE tenant_id = $tenantId`, sąskaita ieškoma ir anuliuojama pagal `id` **ir** `tenant_id` (`SqliteInvoiceRepository.FindById`, `MarkVoid`). Bandymas: Studio A išsaugojo sąskaitą 1; prisijungus `admin-b` (Studio B) ir nurodžius tą patį ID:
- `GET /api/invoices/1` -> **404 `NOT_FOUND`** (svetima sąskaita atrodo kaip neegzistuojanti);
- `POST /api/invoices/1/void` -> **404 `NOT_FOUND`**, Studio A sąskaita lieka `ISSUED`;
- skaičiavimas su Studio A paslauga `DEV` -> **404 `SERVICE_NOT_FOUND`**; Studio B sąrašas tuščias.

Įrodymas: `requests.http` 5–9, testai `TenantIsolationTests` ir `IsolationMatrixTests` (žr. antrą kokybės atributą).

**Rolės**  Veiksmas – sąskaitos anuliavimas. Rolė tikrinama serveryje atributu `[Authorize(Roles = Roles.Admin)]` ties `InvoicesController.Void` (rolė yra žetono teiginys `role`, jį nustato serveris prisijungimo metu). Rezultatai (`requests.http` 12–13): `accountant-a` (ACCOUNTANT) -> **403 Forbidden**, sąskaita nepakinta; `admin-a` (ADMIN) -> **204 No Content**, būsena tampa `VOID` (užklausa 14). Tas pats galioja nustatymų keitimui `PUT /api/settings` (16 -> 403, 17 -> 200). Demonstraciniame puslapyje buhalteriui nustatymų laukai neaktyvūs, bet tai tik patogumas – apsauga yra serveryje.

**Kliento konfigūracija**  Studio A administratorius per `PUT /api/settings` pakeitė PVM iš 0.21 į 0.09 (`TenantSettingsService.UpdateRates` -> `SqlitePricingDataRepository.UpdateTenantRates`, `UPDATE tenants ... WHERE id = $tenantId`). Tas pats S1 skaičiavimas Studio A: be PVM 524.88, PVM 47.24, iš viso **572.12** (buvo 635.10). Studio B skaičiavimas (DESIGN 900 min) prieš ir po pakeitimo – **552.00**, jos PVM lieka 0. Kad pakeitimas paveikė tik A, rodo testas `TenantSettingsTests.StudioAChangesVat_OnlyStudioAResultChanges` (palygina Studio B rezultatą prieš ir po) ir `requests.http` 17–19. Taip pat konfigūruojamas pirmojo užsakymo tarifas (užklausos 22–27).

**API užklausa**  Pavyzdys `POST /api/quotes`. Viskas, ko reikia, ateina su pačia užklausa arba iš DB: žetonas `Authorization` antraštėje neša naudotoją, `tenant_id` ir rolę (parašas tikrinamas raktu iš konfigūracijos, sesijos serveryje nėra); JSON turinys neša eilutes; nuomininko nustatymai, įkainiai, užsakovas, kuponas ir išrašytų sąskaitų skaičius skaitomi iš SQLite kiekvienos užklausos metu. Servisai ir saugyklos registruoti `AddScoped` – sukuriami kiekvienai užklausai ir po jos išmetami; kiekviena DB operacija atidaro naują ryšį (`SqliteDatabase.OpenConnection`). Bendrai naudojami (singleton) objektai – `PricingEngine`, taisyklės, `JwtSettings` – neturi kintančios būsenos. Todėl tą pačią užklausą gali aptarnauti bet kuris kitas serverio procesas, prijungtas prie tos pačios DB ir turintis tą patį JWT raktą.

**Vietinis paleidimas**  Paruošimas aprašytas [README](../README.md#paleidimas-konteineriuose): `cp .env.example .env` ir `.env` faile nustatyti `JWT_KEY`. Paleidimas viena komanda:

```
docker compose up --build
```

`docker-compose.yml` perduoda konteineriui aplinkos kintamuosius `Database__Path`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `Jwt__ExpiresMinutes` (reikšmės iš `.env`). ASP.NET Core konfigūracija aplinkos kintamuosius skaito automatiškai (`__` reiškia skyrių, pvz. `Jwt__Key` -> `Jwt:Key`), o `Program.cs` juos naudoja per `builder.Configuration` (`Database:Path`, `JwtSettings.FromConfiguration`). Be rakto compose nepasileidžia (`${JWT_KEY:?...}`), per trumpas raktas (< 32 simbolių) atmetamas paleidžiant. DB saugoma tome `pricing-data`, API pasiekiama `http://localhost:5080`.

## Architektūros dokumentas ir AI

### Kas pasikeitė nuo I etapo ir kodėl

**Pradinis projektas**  [`docs/PSP_1_etapas.pdf`](PSP_1_etapas.pdf) – 3 skyrius (pagrindinis modulis), 4 skyrius (kokybės atributai), 5 skyrius (pradinė struktūra).

| I etapo planas | Galutinis sprendimas | Pakeitimo priežastis ir pasekmė |
| --- | --- | --- |
| Nuomininkas nurodomas antrašte `X-Tenant-Id` | Nuomininkas imamas iš JWT teiginio `tenant_id`; antraštė pašalinta (`TenantHeader.cs` ištrintas) | Antrašte buvo galima apsimesti bet kuriuo nuomininku. III etapas reikalauja, kad serveris pats nustatytų prisijungusio naudotojo teises. Servisų ir saugyklų keisti nereikėjo – jie ir toliau gauna `TenantContext`, pasikeitė tik jo šaltinis valdikliuose |
| Prisijungimas ir rolės – už apimties ribų | Prisijungimas (`POST /api/auth/login`, PBKDF2 slaptažodžių maišos, JWT) ir dvi rolės: ADMIN, ACCOUNTANT | III etapo reikalavimas. Anuliavimas ir nustatymų keitimas leidžiami tik ADMIN |
| Taisyklių redagavimo sąsaja – už apimties ribų; parametrai tik iš pradinių duomenų | `GET/PUT /api/settings`: PVM, lojalumo, ribos ir pirmojo užsakymo tarifai su patikra 0..1 | III etapo kliento konfigūracijos kriterijus. Pirmojo užsakymo tarifas padarytas nuomininko nustatymu (pagal nutylėjimą 0), todėl ankstesni testai ir demonstracinės sumos nepasikeitė |
| Paleidimas `dotnet run`; grafinė sąsaja nereikalinga | `docker compose up --build`, konfigūracija iš aplinkos kintamųjų; papildomai paprastas demonstracinis puslapis `wwwroot` | III etapas reikalauja konteinerių ir aplinkos kintamųjų. Puslapis palengvina demonstraciją, bet visa logika liko API |
| Diegimas debesyje – už apimties ribų | Render (žr. papildomus balus) | Papildomi balai; tas pats `Dockerfile`, papildomo kodo nereikėjo |
| Kokybės atributas – palaikomumas, kriterijai iš I etapo | Atributas ir kriterijai nepakeisti, visi pasiekti | Pradinis `IDiscountRule` sprendimas **pasiteisino**: taisyklė pridėta nepakeitus variklio ir esamų taisyklių. Patvirtinta ir numatyta kaina – naujiems įvesties duomenims teko keisti modelius ir saugyklas |

### AI panaudojimas

| Įrankis ir užduotis | Kas sugeneruota ir panaudota | Ką atmetėte ar perrašėte ir kodėl | Kaip patikrinote |
| --- | --- | --- | --- |
| Claude (Anthropic): III etapo plano sudarymas pagal reikalavimus ir šabloną | Darbų seka (prisijungimas -> nustatymai -> kokybės atributas -> Docker -> izoliacijos testai -> puslapis -> dokumentas -> debesis) | Diegimą debesyje perkėliau į pabaigą (prieš dokumento užbaigimą), kad būtų diegiama galutinė versija | Plano punktus palyginau su vertinimo lentele |
| Claude: kodo rašymas (JWT prisijungimas ir rolės, nustatymų servisas, `FirstOrderDiscountRule`, Docker failai, izoliacijos testai, demonstracinis puslapis) | Kodas įrašytas į repozitoriją, aš jį peržiūrėjau ir išbandžiau | Reikalavau paprastų konstrukcijų (`if/else`, ciklai, paprasti metodai) be LINQ ir lambda išraiškų, kad galėčiau paaiškinti kodą. Puslapyje radau trūkumus ir paprašiau pataisyti: sumos rodė vieną skaitmenį po kablelio (635.1), nebuvo eilutės šalinimo mygtuko, buhalteris galėjo redaguoti nustatymų laukus | `dotnet test` (61 testas), `requests.http` užklausos L1–27, rankinis bandymas naršyklėje su keliais naudotojais, `docker compose up --build` |
| Claude: testų scenarijai ir laukiamos sumos | Testų idėjos (konfliktai su lojalumu ir kuponu, izoliacijos matrica) | Laukiamas sumas sutikrinau su I etapo taisyklėmis R1–R6 | Sumas perskaičiavau; izoliacijos testų vertę patikrinau mutacija: laikinai pašalinus `tenant_id` filtrus, 7 testai krito |
| Claude: Docker ir WSL diegimo problemos | Nurodymai, kaip įdiegti Docker į D diską ir išspręsti WSL klaidas | – | Veikiantis `docker run hello-world` ir `docker compose up --build` |
| Claude: šio dokumento juodraštis | Dokumento struktūra ir tekstas pagal šabloną | Parašiau "AI panaudojimas"  skyrį | Kiekvieną teiginį sutikrinau su kodu, testais ir `requests.http` rezultatais |

**AI kaip sistemos funkcija**  Netaikoma – sistemoje AI nenaudojamas, kainodara deterministinė.

## Papildomų balų įrodymai

**Diegimas debesyje** – Sistema įdiegta Render platformoje kaip Docker paslauga iš GitHub repozitorijos `main` šakos: [įrašyti adresą, pvz. `https://pricing-xxxx.onrender.com`]. Debesyje parodomas visas pagrindinis scenarijus per demonstracinį puslapį arba `requests.http`: prisijungimas -> S1 (635.10) -> S2 išsaugojimas (968.00) -> S3 (422 `PROMO_EXPIRED`) -> Studio B negali atidaryti Studio A sąskaitos (404) -> buhalter  is negali anuliuoti (403). Diegimo pakartojimas: Render -> New -> Web Service -> repozitorija, Language: Docker, aplinkos kintamieji `PORT=8080`, `Database__Path=/data/pricing.db`, `Jwt__Key=<≥32 simbolių>`; kiekvienas `git push` į `main` sukuria naują diegimą automatiškai. Apribojimas: nemokamos paslaugos failų sistema laikina, todėl po perkrovimo DB sukuriama iš naujo su pradiniais duomenimis; ilgalaikiam saugojimui reikėtų mokamo disko arba valdomos DB.

**Antras kokybės atributas** – **Nuomininkų duomenų izoliacija (saugumas).** Sprendimas: `TenantContext` – privalomas kiekvieno serviso ir saugyklos metodo parametras, kuriamas tik iš JWT; kiekviena SQL užklausa filtruoja `tenant_id`; DB lygmeniu `tenant_id NOT NULL` ir sudėtiniai raktai.

Pakartojamas bandymas: `dotnet test --filter "FullyQualifiedName~Isolation"` (pradiniai duomenys – du nuomininkai iš `SeedData.cs`, kiekvienas testas su savo SQLite DB atmintyje; Studio A išsaugo sąskaitą, Studio B bando kiekvieną veiksmą su Studio A identifikatoriais).

| Sėkmės kriterijus | Faktinis rezultatas | Išvada ir įrodymas |
| --- | --- | --- |
| Kiekvienam viešam serviso veiksmui, priimančiam įrašo ID arba grąžinančiam sąrašą, yra izoliacijos testas, ir visi atmeta svetimą įrašą | `IsolationMatrixTests` – parametrizuotas testas (8 atvejai): sąskaitos skaitymas ir anuliavimas -> `NOT_FOUND`; skaičiavimas ir išsaugojimas su svetimu užsakovu, paslauga, kuponu -> `*_NOT_FOUND`. Po kiekvieno bandymo tikrinama, kad Studio A sąskaita liko `ISSUED`, o Studio B nieko neišsaugojo. Papildomai: Studio B sąrašas tuščias; Studio B nustatymų keitimas nepaveikia Studio A (S1 lieka 635.10) | **Pasiekta.** `tests/Pricing.Tests/Application/IsolationMatrixTests.cs`, `TenantIsolationTests.cs` |
| Įrašas be nuomininko neišsaugomas | `TenantIsolationTests.InvoiceWithoutTenantId_IsRejectedByDatabase` – DB atmeta įrašą be `tenant_id` | **Pasiekta.** |
| Testai iš tikrųjų aptinka izoliacijos pažeidimą | Mutacijos bandymas: laikinai pašalinus `tenant_id` sąlygą iš sąskaitų ir užsakovų užklausų, **7 testai krito** (4 matricos atvejai ir 3 ankstesni izoliacijos testai); atkūrus kodą – visi praeina | **Pasiekta.** Testai saugo nuo regresijos |

Išimtis: prisijungimas (`AuthService.Login`) sąmoningai nefiltruojamas pagal nuomininką – jo metu nuomininkas dar nežinomas, jį nustato naudotojo vardas, o toliau nuomininkas imamas iš žetono.
