# Kainodaros variklis (kursinio darbo III dalis – galutinis SaaS sprendimas)

Daugiaklientė (multi-tenant) sistema, kuri pagal nuomininko kainoraštį, nuolaidų taisykles ir PVM tarifą
apskaičiuoja sąskaitos kainą su išklotine. Naudotojai prisijungia, turi roles, o kiekviena organizacija
mato tik savo duomenis ir gali keisti savo nustatymus.

| Dokumentas | Kur |
|---|---|
| **Architektūros dokumentas (III dalis)** | [`docs/architekturos-dokumentas.md`](docs/architekturos-dokumentas.md) |
| Kokybės atributo bandymo rezultatai | [`docs/irodymai/`](docs/irodymai/) – žr. [Kokybės atributo bandymas](#kokybės-atributo-bandymas) |
| Projektavimo dokumentas (I dalis) | [`docs/PSP_1_etapas.pdf`](docs/PSP_1_etapas.pdf) |
| Debesyje veikianti versija | https://psp-university.onrender.com |

## Reikalingi įrankiai

| Įrankis | Kam |
|---|---|
| Docker Desktop (su `docker compose`) | paleidimui konteineriuose |
| .NET SDK 10.0.x (`dotnet --version` → `10.0.…`) | testams ir paleidimui be Docker |
| Git | repozitorijai parsisiųsti ir kokybės atributo `git diff` bandymui |
| JetBrains Rider / Visual Studio / VS Code su „REST Client“ | nebūtina, `requests.http` užklausoms |

NuGet paketai atsiunčiami automatiškai (reikia interneto): `Microsoft.Data.Sqlite`,
`Microsoft.AspNetCore.Authentication.JwtBearer`, `xunit`. Versijos – projektų `.csproj` failuose.

## Paleidimas konteineriuose

Pradinis paruošimas (vieną kartą):

```
git clone <repozitorijos-nuoroda>
cd <repozitorijos-aplankas>
cp .env.example .env
```

`.env` faile pakeisti `JWT_KEY` į atsitiktinį bent 32 simbolių tekstą (`.env` į git nekeliamas).

Paleidimas **viena komanda**:

```
docker compose up --build
```

Sistema pasiekiama **http://localhost:5080** (demonstracinis puslapis) ir `http://localhost:5080/api/...`.
Sustabdyti – Ctrl+C. Pradėti su švaria DB: `docker compose down -v`.

### Konfigūracija iš aplinkos kintamųjų

`docker-compose.yml` perduoda konteineriui šiuos kintamuosius (reikšmės iš `.env`). ASP.NET Core juos skaito
automatiškai, `__` reiškia konfigūracijos skyrių (`Jwt__Key` → `Jwt:Key`).

| Kintamasis | `.env` raktas | Numatyta | Paskirtis |
|---|---|---|---|
| `Jwt__Key` | `JWT_KEY` | – (privaloma, ≥ 32 simboliai) | JWT parašo raktas |
| `Jwt__Issuer`, `Jwt__Audience` | `JWT_ISSUER`, `JWT_AUDIENCE` | `pricing-api` | žetono išdavėjas ir auditorija |
| `Jwt__ExpiresMinutes` | `JWT_EXPIRES_MINUTES` | `480` | žetono galiojimas |
| `Database__Path` | – | `/data/pricing.db` | SQLite failas tome `pricing-data` |
| prievadas | `API_PORT` | `5080` | prievadas kompiuteryje |

### Paleidimas be Docker

```
dotnet run --project src/Pricing.Api
```

Naudojamas `appsettings.Development.json` raktas (tik kūrimui). DB – `src/Pricing.Api/pricing.db`;
pradėti iš naujo – sustabdyti programą ir ištrinti šį failą.

## Naudotojai ir rolės

| Naudotojas | Slaptažodis | Nuomininkas | Rolė |
|---|---|---|---|
| `admin-a` | `AdminA123!` | Studio A | ADMIN |
| `accountant-a` | `AccountantA123!` | Studio A | ACCOUNTANT |
| `admin-b` | `AdminB123!` | Studio B | ADMIN |
| `accountant-b` | `AccountantB123!` | Studio B | ACCOUNTANT |

ACCOUNTANT gali skaičiuoti, išsaugoti ir peržiūrėti sąskaitas bei nustatymus. ADMIN papildomai gali
anuliuoti sąskaitas ir keisti nuomininko nustatymus. Slaptažodžiai DB saugomi PBKDF2 maišomis.

## Testai

```
dotnet test
```

Laukiamas rezultatas: **61 testas, visi sėkmingi** (`Failed: 0, Passed: 61`; parametrizuotų testų
kiekviena eilutė skaičiuojama atskirai). Programos paleisti nereikia: integraciniai testai susikuria
savo SQLite DB atmintyje.

| Testų klasė | Testų | Ką tikrina |
|---|---|---|
| `Domain/PricingEngineTests` | 8 | S1, R1 laiko apvalinimas, R2 pakopos, klaidos `INVALID_MINUTES`, `EMPTY_LINES`, per didelis laikas |
| `Domain/DiscountRulesTests` | 6 | S2 (R3 konfliktas + R4 riba), S3 (`PROMO_EXPIRED`), ribiniai atvejai |
| `Domain/DiscountCombinationTests` | 10 | lentelės tipo testas: 10 nuolaidų derinių |
| `Domain/MoneyTests` | 1 | R6 apvalinimas iki lyginio |
| `Domain/FirstOrderDiscountRuleTests` | 4 | **kokybės atributas:** nauja 7 % pirmojo užsakymo taisyklė ir jos konfliktai |
| `Application/FirstOrderFlowTests` | 1 | **kokybės atributas:** visas kelias per DB (pirma sąskaita 56.26, antra 60.50, Studio B nepaveikta) |
| `Application/TenantIsolationTests` | 8 | S4 ir nuomininkų izoliacija, įrašas be `tenant_id` |
| `Application/IsolationMatrixTests` | 10 | **antras atributas:** Studio B bando kiekvieną veiksmą su Studio A ID |
| `Application/InvoiceServiceTests` | 5 | išsaugojimas ir nuskaitymas, S3 nieko neišsaugo, anuliavimas |
| `Application/TenantSettingsTests` | 3 | nustatymo pakeitimas veikia tik savo nuomininką, reikšmių patikra |
| `Application/AuthServiceTests` | 3 | prisijungimas, neteisingas slaptažodis, nežinomas naudotojas |
| `Application/PasswordHasherTests` | 2 | slaptažodžių maiša ir patikra |

## Kokybės atributo bandymas

**Palaikomumas:** nauja nuolaidos taisyklė (7 % pirmajam užsakymui) pridėta nekeičiant esamų taisyklių ir
`PricingEngine`. Darbas atliktas šakoje `feature/first-order-discount` (komitas `520c203`, pradžia – `c9019d1`).
Kriterijai ir rezultatai – architektūros dokumento skyriuje „Pagrindinis kokybės atributas“.

Pakartojimas:

```
git diff --stat c9019d1 520c203
git diff --stat c9019d1 520c203 -- src/Pricing.Domain/PricingEngine.cs src/Pricing.Domain/Discounts/ tests/Pricing.Tests/Domain/PricingEngineTests.cs tests/Pricing.Tests/Domain/DiscountRulesTests.cs
dotnet test
dotnet test --filter "FullyQualifiedName~FirstOrder"
```

Pirma komanda rodo 16 pakeistų failų, antra – tik naują `FirstOrderDiscountRule.cs`, trečia – visi 61 testai
sėkmingi, ketvirta – 5 naujos taisyklės testai. Išsaugoti rezultatai:
`docs/irodymai/kokybes-atributas-diff.txt` ir `docs/irodymai/testai.txt`.

Gyvai: `requests.http` užklausos 22–27 arba puslapyje – `admin-a` nustatymuose įrašo pirmojo užsakymo
nuolaidą 0.07, tada `client-a-01` pirma sąskaita (DEV 60 min) – 56.26, antra – 60.50.

**Antras atributas – izoliacija:** `dotnet test --filter "FullyQualifiedName~Isolation"` (18 testų).

## Demonstracinis puslapis

http://localhost:5080 – prisijungimas, skaičiavimas ir išsaugojimas, sąskaitų sąrašas ir anuliavimas,
nuomininko nustatymai. Puslapis (`src/Pricing.Api/wwwroot`) tik siunčia tas pačias API užklausas ir parodo
atsakymus; visa logika ir teisių patikra – serveryje. Žetonas laikomas tik puslapio atmintyje
(perkrovus puslapį reikia prisijungti iš naujo).

## API

Visoms užklausoms, išskyrus prisijungimą, reikia antraštės `Authorization: Bearer <žetonas>`.
Nuomininkas nustatomas iš žetono.

| Metodas ir kelias | Veiksmas | Rolė | Sėkmė |
|---|---|---|---|
| `POST /api/auth/login` | Prisijungti, gauti žetoną | – | 200 |
| `POST /api/quotes` | Apskaičiuoti kainą (neišsaugoti) | bet kuri | 200 + išklotinė |
| `POST /api/invoices` | Apskaičiuoti ir išsaugoti sąskaitą | bet kuri | 201 + sąskaita |
| `GET /api/invoices` | Savo nuomininko sąskaitos | bet kuri | 200 |
| `GET /api/invoices/{id}` | Viena sąskaita | bet kuri | 200 |
| `POST /api/invoices/{id}/void` | Anuliuoti sąskaitą | ADMIN | 204 |
| `GET /api/settings` | Nuomininko nustatymai | bet kuri | 200 |
| `PUT /api/settings` | Keisti PVM, lojalumo, ribos, pirmojo užsakymo tarifus (0..1) | ADMIN | 200 |

Užklausos pavyzdys (`POST /api/invoices`):

```json
{
  "clientId": "client-a-02",
  "invoiceDate": "2026-11-10",
  "promoCode": "WELCOME15",
  "lines": [ { "serviceCode": "DEV", "minutes": 1200 } ]
}
```

Klaidos grąžinamos forma `{ "error": "KODAS", "message": "..." }`:

| HTTP | Kodas | Kada |
|---|---|---|
| 400 | `INVALID_SETTINGS` | nustatymo reikšmė ne 0..1 arba trūksta privalomos |
| 400 | – (ASP.NET `ProblemDetails`) | sugadintas JSON arba netinkamas lauko tipas |
| 401 | `INVALID_CREDENTIALS` | neteisingas vardas ar slaptažodis |
| 401 | – (tuščias atsakymas) | nėra žetono arba jis negalioja |
| 403 | – (tuščias atsakymas) | rolė neturi teisės (pvz. ACCOUNTANT anuliuoja) |
| 404 | `CLIENT_NOT_FOUND`, `SERVICE_NOT_FOUND`, `PROMO_NOT_FOUND`, `TENANT_NOT_FOUND` | įrašas nerastas **šio** nuomininko duomenyse |
| 404 | `NOT_FOUND` | sąskaitos nėra arba ji priklauso kitam nuomininkui (atsakymas vienodas) |
| 422 | `PROMO_EXPIRED` | kuponas negalioja sąskaitos datai (R5) |
| 422 | `INVALID_MINUTES`, `EMPTY_LINES` | netinkamas eilutės laikas arba nėra eilučių |

## Demonstravimo žingsniai (`requests.http`)

Paleisti sistemą su švaria DB ir vykdyti užklausas iš eilės nuo L1 (prisijungimai išsaugo žetonus).

| Nr. | Scenarijus | Laukiamas rezultatas |
|---|---|---|
| L1–L3 | Prisijungia `accountant-a`, `admin-a`, `admin-b` | 200, žetonas |
| L4 | Neteisingas slaptažodis | 401 `INVALID_CREDENTIALS` |
| 1–3 | S1, S2 (išsaugoma), S3 | 635.10; 201 `id` 1, 968.00; 422 `PROMO_EXPIRED` |
| 4 | Studio A sąrašas | viena sąskaita |
| 5–9 | Izoliacija: Studio B su Studio A sąskaita / paslauga | 404; Studio B sąrašas tuščias; Studio A sąskaita `ISSUED` |
| 10 | Studio B savo taisyklės | 552.00 |
| 11 | Be žetono | 401 |
| 12–14 | Rolės: buhalteris anuliuoja / administratorius anuliuoja | 403 / 204, būsena `VOID` |
| 15–21 | Nustatymai: peržiūra, buhalteris keičia (403), Studio A PVM 9 % → S1 572.12, Studio B 552.00, netinkama reikšmė (400), grąžinama 21 % | |
| 22–27 | Kokybės atributas: pirmojo užsakymo nuolaida | 56.26, po to 60.50; Studio B 552.00 |

## Pavyzdiniai duomenys

| Nustatymas | Studio A (`studio-a`) | Studio B (`studio-b`) |
|---|---|---|
| Paslaugos (€/val.) | DEV 50, CONS 70 | DESIGN 40, ILLUS 35 |
| Apimties nuolaida | nuo 10 val. – 5 %, nuo 20 val. – 10 % | nuo 15 val. – 8 % |
| Lojalumo nuolaida | 5 % | nenaudojama |
| Pirmojo užsakymo nuolaida | 0 (įjungiama nustatymuose) | 0 |
| Kuponai | SPRING10 – 10 %, iki 2026-12-31; WELCOME15 – 15 %, iki 2027-06-30 | nėra |
| Bendra nuolaidų riba | 20 % | 15 % |
| PVM | 21 % | 0 % |
| Užsakovai | `client-a-01` (paprastas), `client-a-02` (lojalus) | `client-b-01` |

Duomenys įrašomi iš `src/Pricing.Infrastructure/SeedData.cs` tik į tuščią DB.

## Projekto struktūra

| Projektas | Atsakomybė | Priklauso nuo |
|---|---|---|
| `src/Pricing.Domain` | Taisyklės R1–R6, `PricingEngine`, nuolaidų taisyklės (`IDiscountRule`). Be DB ir HTTP. | – |
| `src/Pricing.Application` | `InvoiceService`, `AuthService`, `TenantSettingsService`, `TenantContext`, saugyklų sąsajos | Domain |
| `src/Pricing.Infrastructure` | SQLite schema, pradiniai duomenys, saugyklos (`WHERE tenant_id = ...`) | Application, Domain |
| `src/Pricing.Api` | Valdikliai, JWT, rolės, klaidos → HTTP kodai, demonstracinis puslapis `wwwroot` | Application, Infrastructure |
| `tests/Pricing.Tests` | xUnit testai | Domain, Application, Infrastructure |

Naujos nuolaidos taisyklės pridėjimas: nauja klasė, įgyvendinanti `IDiscountRule`, ir viena eilutė
`src/Pricing.Api/Program.cs`. `PricingEngine` keisti nereikia.

## Dažnos problemos

| Požymis | Priežastis ir sprendimas |
|---|---|
| `JWT_KEY` klaida paleidžiant compose | nėra `.env` arba jame nenustatytas `JWT_KEY` – `cp .env.example .env` ir įrašyti raktą |
| `Jwt:Key turi būti bent 32 simbolių` | per trumpas raktas – pailginti |
| Prievadas 5080 užimtas | veikia kita kopija (`dotnet run` ar konteineris) – ją sustabdyti arba pakeisti `API_PORT` |
| S2 grąžina ne `id` 1 | DB liko nuo ankstesnio paleidimo – `docker compose down -v` arba ištrinti `src/Pricing.Api/pricing.db` |
| Visos užklausos grąžina 401 | nepaleista L1–L3 arba žetonas pasibaigė – prisijungti iš naujo |
| Puslapis rodo seną versiją | perkrauti su Ctrl+F5 |

## Žinomi apribojimai

- Naudotojų registracijos ir slaptažodžių keitimo nėra – naudotojai iš `SeedData.cs`.
- Kainoraščių, kuponų ir užsakovų redagavimo nėra; keičiami tik nuomininko tarifai.
- Užklausa be `invoiceDate` netikrinama (data tampa 0001-01-01). Taisymo vieta – `InvoiceService.BuildInput`.
- Automatinių HTTP lygmens testų nėra – API tikrinama `requests.http` ir puslapiu.
- Nemokamame Render plane DB nėra ilgalaikė: po perkrovimo sukuriama iš naujo su pradiniais duomenimis.
