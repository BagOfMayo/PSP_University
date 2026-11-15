# Kainodaros variklis (kursinio darbo II dalis – veikiantis prototipas)

Daugiakliento (multi-tenant) sistema, kuri pagal nuomininko kainoraštį, nuolaidų taisykles ir PVM tarifą
apskaičiuoja sąskaitos kainą su išklotine. Projektavimo dokumentas (I dalis) – aplanke `docs/`.

## Reikalingi įrankiai

| Įrankis | Versija | Pastaba |
|---|---|---|
| .NET SDK | 10.0.x (patikrinti: `dotnet --version` turi rodyti `10.0.…`) | https://dotnet.microsoft.com/download/dotnet/10.0 arba `winget install Microsoft.DotNet.SDK.10` |
| Git | bet kuri dabartinė | repozitorijai parsisiųsti |
| JetBrains Rider arba Visual Studio | nebūtina | `requests.http` užklausoms paleisti (VS Code – su „REST Client“ plėtiniu) |

NuGet paketai atsiunčiami automatiškai pirmo `dotnet run` / `dotnet test` metu (tam reikia interneto).
Jų tikslios versijos nurodytos projektų failuose:

| Paketas | Kur nurodyta versija | Paskirtis |
|---|---|---|
| `Microsoft.Data.Sqlite` | `src/Pricing.Infrastructure/Pricing.Infrastructure.csproj` | SQLite duomenų bazė (atskiro DB serverio nereikia) |
| `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` | `tests/Pricing.Tests/Pricing.Tests.csproj` | automatiniai testai |

API raktų ir papildomos konfigūracijos nereikia.

## Paleidimas (viena komanda)

```
git clone <repozitorijos-nuoroda>
cd <repozitorijos-aplankas>
dotnet run --project src/Pricing.Api
```

API veikia adresu **http://localhost:5080**. Pirmą kartą paleidus sukuriamas failas
`src/Pricing.Api/pricing.db` su lentelėmis ir dviem pavyzdiniais nuomininkais.

**Pradėti iš naujo:** sustabdyti programą (Ctrl+C) ir ištrinti `src/Pricing.Api/pricing.db`.

## Testai

```
dotnet test
```

Laukiamas rezultatas: **37 testai, visi sėkmingi** (išvestyje `Failed: 0`, `Passed: 37`;
lentelės tipo testo 10 eilučių skaičiuojamos kaip 10 testų). 24 testai tikrina domeną be duomenų bazės,
13 – visą kelią per SQLite duomenų bazę.
Programos prieš tai paleisti nereikia. Testai nenaudoja `pricing.db`: kiekvienas integracinis testas
susikuria savo SQLite DB atmintyje ir ją ištrina pasibaigus.

| Testų klasė | Testų | Ką tikrina |
|---|---|---|
| `Domain/PricingEngineTests` | 7 | S1, R1 laiko apvalinimas, R2 pakopos ir jų ribos, klaidos `INVALID_MINUTES`, `EMPTY_LINES` |
| `Domain/DiscountRulesTests` | 6 | S2 (R3 konfliktas + R4 riba), S3 (`PROMO_EXPIRED`), paskutinė kupono galiojimo diena, lojalumas po apimties nuolaidos, lygios naudos atvejis, apimties nuolaida virš ribos |
| `Domain/DiscountCombinationTests` | 10 | lentelės tipo testas (`[Theory]`): 10 nuolaidų derinių su ranka apskaičiuotomis sumomis; kiekvienam – nuolaidos neviršija ribos |
| `Domain/MoneyTests` | 1 | R6 apvalinimas iki lyginio |
| `Application/TenantIsolationTests` | 8 | S4 ir nuomininkų izoliacija: skaitymas, sąrašas, anuliavimas, svetimas užsakovas / paslauga / kuponas, įrašas be `tenant_id` |
| `Application/InvoiceServiceTests` | 5 | visas kelias per DB: išsaugojimas ir nuskaitymas (S2), S3 nieko neišsaugo, Studio B taisyklės, nežinomas nuomininkas, savos sąskaitos anuliavimas |

## Kainodaros taisyklės (I dalies R1–R6)

| Taisyklė | Kaip veikia | Kur kode |
|---|---|---|
| R1 laikas | eilutės minutės apvalinamos aukštyn iki 15 min; 0 ar mažiau – klaida `INVALID_MINUTES` | `TimeRounding` |
| R2 apimties nuolaida | taikoma didžiausia pasiekta pakopa (pakopos riba įskaitoma), skaičiuojama nuo tarpinės sumos | `VolumeDiscountRule` |
| R3 lojalumas ar kuponas | kartu netaikomi: abu skaičiuojami nuo sumos po apimties nuolaidos, lieka didesnis, lygių atveju – kuponas; kitas rodomas tarp netaikytų su priežastimi | `PricingEngine.ApplyBestInGroup` |
| R4 bendra riba | nuolaidų suma negali viršyti nuomininko ribos (% nuo tarpinės sumos); perteklius atimamas nuo paskutinės pritaikytos nuolaidos, prireikus – ir nuo ankstesnių | `PricingEngine.ApplyDiscountCap` |
| R5 kuponas | turi priklausyti tam pačiam nuomininkui (kitaip `PROMO_NOT_FOUND`) ir galioti sąskaitos datai (kitaip `PROMO_EXPIRED`) | paieška – `InvoiceService` ir `SqlitePricingDataRepository`, galiojimas – `CouponDiscountRule` |
| R6 apvalinimas | eilučių sumos, nuolaidos, riba ir PVM apvalinami iki cento bankininko būdu (vidurio reikšmė – iki lyginio skaitmens); PVM skaičiuojamas vieną kartą nuo sumos be PVM | `Money.Round2` |

Naujos nuolaidos taisyklės pridėjimas: nauja klasė, įgyvendinanti `IDiscountRule`, ir viena eilutė
`src/Pricing.Api/Program.cs` (bei `TestData.CreateEngine()` testams). `PricingEngine` keisti nereikia.

## Nuomininkų izoliacija

- Kiekviena užklausa privalo turėti antraštę `X-Tenant-Id` (kitaip 400 `TENANT_REQUIRED`). API ją iškart paverčia
  `TenantContext`, o be jo negalima iškviesti nė vieno `InvoiceService` ar saugyklos metodo.
- Kiekviena SQL užklausa filtruoja `WHERE tenant_id = $tenantId`; sąskaitos ieškoma pagal `id` **ir** `tenant_id`.
  Visos reikšmės perduodamos SQL parametrais.
- Įrašant sąskaitą `tenant_id` imamas iš konteksto, ne iš užklausos turinio.
- Svetima sąskaita atrodo kaip neegzistuojanti: tas pats 404 `NOT_FOUND`.
- Duomenų bazėje kiekvienoje lentelėje `tenant_id` privalomas (`NOT NULL`), raktai sudėtiniai (`tenant_id` + kodas).
- Tai tikrina `TenantIsolationTests` (8 testai) ir `requests.http` užklausos 5–9.

## Konfigūracija

| Kas | Kur | Reikšmė |
|---|---|---|
| Prievadas | `src/Pricing.Api/Properties/launchSettings.json` | `http://localhost:5080` |
| Duomenų bazė | `src/Pricing.Api/Program.cs` | `pricing.db` projekto aplanke |
| Nuomininkas | HTTP antraštė `X-Tenant-Id` | `studio-a` arba `studio-b` (privaloma kiekvienai užklausai) |
| Nuolaidų taisyklės | `src/Pricing.Api/Program.cs` (kompozicijos šaknis) | `VolumeDiscountRule`, `LoyaltyDiscountRule`, `CouponDiscountRule` |

## Pavyzdiniai duomenys

| Nustatymas | Studio A (`studio-a`) | Studio B (`studio-b`) |
|---|---|---|
| Paslaugos (€/val.) | DEV 50, CONS 70 | DESIGN 40, ILLUS 35 |
| Apimties nuolaida | nuo 10 val. – 5 %, nuo 20 val. – 10 % | nuo 15 val. – 8 % |
| Lojalumo nuolaida | 5 % | nenaudojama |
| Kuponai | SPRING10 – 10 %, galioja iki 2026-12-31; WELCOME15 – 15 %, iki 2027-06-30 | nėra |
| Bendra nuolaidų riba | 20 % | 15 % |
| PVM | 21 % | 0 % |
| Užsakovai | `client-a-01` (paprastas), `client-a-02` (lojalus) | `client-b-01` |

Duomenys įrašomi iš `src/Pricing.Infrastructure/SeedData.cs` tik į tuščią duomenų bazę:
pakeitus šį failą, reikia ištrinti `src/Pricing.Api/pricing.db`.

## API

Visoms užklausoms reikalinga antraštė `X-Tenant-Id`.

| Metodas ir kelias | Veiksmas | Sėkmė |
|---|---|---|
| `POST /api/quotes` | Apskaičiuoti kainą (neišsaugoti) | 200 + išklotinė |
| `POST /api/invoices` | Apskaičiuoti ir išsaugoti sąskaitą | 201 + sąskaita |
| `GET /api/invoices` | Šio nuomininko sąskaitų sąrašas | 200 |
| `GET /api/invoices/{id}` | Viena sąskaita | 200 |
| `POST /api/invoices/{id}/void` | Anuliuoti sąskaitą | 204 |

Užklausos pavyzdys:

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
| 400 | `TENANT_REQUIRED` | nėra `X-Tenant-Id` antraštės |
| 400 | – (ASP.NET `ProblemDetails` formatas) | sugadintas JSON arba netinkamas lauko tipas |
| 404 | `TENANT_NOT_FOUND` | nežinomas nuomininkas skaičiuojant ar išsaugant (sąrašas tokiam nuomininkui tiesiog tuščias) |
| 404 | `CLIENT_NOT_FOUND`, `SERVICE_NOT_FOUND`, `PROMO_NOT_FOUND` | įrašas nerastas **šio** nuomininko duomenyse |
| 404 | `NOT_FOUND` | sąskaitos nėra arba ji priklauso kitam nuomininkui (atsakymas vienodas) |
| 422 | `PROMO_EXPIRED` | kuponas pasibaigęs sąskaitos datai (R5) |
| 422 | `INVALID_MINUTES`, `EMPTY_LINES` | eilutės laikas ≤ 0 arba nėra eilučių |
| 500 | – | nenumatyta klaida (priežastis matyti programos konsolėje) |

## Demonstravimo žingsniai

1. Paleisti: `dotnet run --project src/Pricing.Api` (prieš tai ištrinti seną `pricing.db`, jei toks yra).
2. Atidaryti `requests.http` ir paleisti užklausas iš eilės:

| Nr. | Scenarijus | Laukiamas rezultatas |
|---|---|---|
| 1 | S1 – įprastas skaičiavimas (Studio A) | 200, `total` 635.10 |
| 2 | S2 – lojalumas prieš kuponą + riba, išsaugoma | 201, `id` 1, `total` 968.00, kupono nuolaida 135.00 → 100.00, `LOYALTY` tarp `notApplied` |
| 3 | S3 – pasibaigęs kuponas | 422, `PROMO_EXPIRED` |
| 4 | Studio A sąrašas | viena sąskaita (S3 neišsaugota) |
| 5 | S4 – Studio B atidaro Studio A sąskaitą 1 | 404, `NOT_FOUND` |
| 6 | S4 – Studio B skaičiuoja su DEV | 404, `SERVICE_NOT_FOUND` |
| 7 | Studio B sąrašas | `[]` |
| 8 | Studio B anuliuoja Studio A sąskaitą 1 | 404, `NOT_FOUND` |
| 9 | Studio A sąskaita 1 | `status` vis dar `ISSUED` |
| 10 | Studio B savo taisyklės (15 val. DESIGN) | 200, 8 % nuolaida, PVM 0, `total` 552.00 |
| 11 | Be antraštės | 400, `TENANT_REQUIRED` |

3. Sustabdyti programą (Ctrl+C) ir paleisti testus: `dotnet test`.

## Dažnos problemos

| Požymis | Priežastis ir sprendimas |
|---|---|
| `dotnet` neatpažįstama komanda | .NET SDK neįdiegtas arba terminalas atidarytas prieš diegimą – įdiegti ir atidaryti naują terminalą |
| `address already in use` / prievadas 5080 užimtas | jau veikia kita programos kopija – ją sustabdyti, arba pakeisti prievadą `launchSettings.json` ir `requests.http` |
| S2 grąžina ne `id` 1, o 5–9 užklausos rodo kitus rezultatus | DB liko nuo ankstesnio paleidimo – sustabdyti programą ir ištrinti `src/Pricing.Api/pricing.db` |
| Pakeistas `SeedData.cs`, bet niekas nepasikeitė | pradiniai duomenys įrašomi tik į tuščią DB – sustabdyti programą ir ištrinti `src/Pricing.Api/pricing.db` |
| API grąžina 500 | nenumatyta klaida – jos tekstas ir vieta matyti programos konsolėje |

## Projekto struktūra

| Projektas | Atsakomybė | Priklauso nuo |
|---|---|---|
| `src/Pricing.Domain` | Kainodaros taisyklės R1–R6, `PricingEngine`, nuolaidų taisyklės. Be DB ir HTTP. | – |
| `src/Pricing.Application` | `InvoiceService`, `TenantContext`, saugyklų sąsajos | Domain |
| `src/Pricing.Infrastructure` | SQLite schema, pradiniai duomenys, saugyklos (`WHERE tenant_id = ...`) | Application, Domain |
| `src/Pricing.Api` | HTTP valdikliai, `X-Tenant-Id` → `TenantContext`, klaidos → HTTP kodai | Application, Infrastructure |
| `tests/Pricing.Tests` | xUnit testai | Domain, Application, Infrastructure |

## Skirtumai nuo I dalies projekto

- Pridėti sąskaitų sąrašas ir anuliavimas: II dalyje reikia parodyti, kad nuomininkas negali nei perskaityti,
  nei pakeisti kito nuomininko duomenų, o tam reikia veiksmo, kuris keičia išsaugotą sąskaitą.
- R4 apibendrinta: jei paskutinės nuolaidos neužtenka pertekliui padengti, mažinamos ir ankstesnės.
- R5 padalyta: priklausymą nuomininkui užtikrina paieška duomenų bazėje, galiojimą – domeno taisyklė.
- R6 išplėsta: iki cento apvalinama ir eilutės suma. Su 15 min vienetu ir sveikais eurais už valandą
  rezultatai nepasikeičia; tai svarbu tik įkainiams su centais.

## Žinomi apribojimai

- Nuomininkas nurodomas antrašte ir ja pasitikima; III etape ją pakeis prisijungimas ir rolės.
- Kainoraščių ir taisyklių redagavimo sąsajos nėra – duomenys iš `SeedData.cs` (III etape – nuomininkų konfigūravimas).
- Užklausa be `invoiceDate` netikrinama: data tampa 0001-01-01, todėl praeina ir pasibaigęs kuponas.
  Be `clientId` grąžinama 404 `CLIENT_NOT_FOUND`, nors tiktų 400. Taisymo vieta – `InvoiceService.BuildInput` pradžia.
- Automatinių HTTP testų nėra – API tikrinama `requests.http` užklausomis.
- Konteinerizuoto paleidimo dar nėra.