# REZ-101: Mapa wpływu zmiany początku tygodnia

Zmiana: REZ-101 wprowadza tydzień od poniedziałku 06:00 czasu lokalnego biura do następnego poniedziałku 06:00 (wyłącznie) i nowe pole `weekly_booking_count` w `GET /rooms`. Źródło reguły: OpenWiki, `openwiki/week-policy.md`, sekcja `finance-week`. Wszystkie istniejące definicje tygodnia w trzech repozytoriach zaczynają się w poniedziałek o 00:00.

Metoda:

- Jeden agent na repozytorium (`claude -p`, tylko do odczytu: Read, Grep, Glob, LSP). Agenci dostali tylko `.plans/REZ-101.md` i nie znali wcześniejszej mapy ani decyzji.
- Wyniki agentów scaliłem z wcześniejszą mapą, którą zrobiłem sam. Najważniejsze nowe ustalenia agentów sprawdziłem w kodzie: regułę 9 w `tickets/REZ-100.md`, brak `[Authorize]` na `RoomsController`, `OccupancyCacheKey`, `occupancy-caption.ts` i `minimum_notice`.
- Nikt nie uruchamiał testów. Kod się nie zmienił.

Oznaczenia:

- **Ustalenie**: wynika wprost z przeczytanego kodu.
- **Przypuszczenie**: wniosek, którego nie potwierdzono uruchomieniem ani źródłem.

## Podsumowanie

1. **Konflikt dostępu.** Reguła 9 w `tickets/REZ-100.md` mówi, że liczniki sali widzi tylko office manager biura i administrator, „także przy odczycie przez API”. `GET /rooms` nie ma `[Authorize]`. Nowe pole zobaczą więc pracownicy i klienci anonimowi. Plan REZ-101 tego nie rozwiązuje.
2. **Konflikt z raportem.** `rezerwo-reports/definicje.md` definiuje tydzień od poniedziałku 00:00 i każe innym systemom dawać te same wyniki pod nazwą `bookings_in_week`. `tickets/REZ-100.md` zapowiada zgodność licznika z raportem jako późniejszy krok tego story. Dla rezerwacji z poniedziałku od 00:00 do 05:59 czasu lokalnego API i raport dadzą różne tygodnie.
3. **Test e2e kontraktu pól.** `rezerwo-e2e/tests/api-rooms.spec.ts` sprawdza dokładny zestaw 7 pól `GET /rooms` dla pracownika (`X-User-Id: 1`). Pole widoczne dla wszystkich złamałoby ten test, gdy działa projekt `api` (ustawiony `REZERWO_API_URL`). Po decyzji 5 pracownik nie dostaje pola, więc test przechodzi bez zmian.
4. **Dane testowe.** Przez `POST /bookings` nie da się utworzyć rezerwacji na granicy tygodnia, bo biuro działa w godzinach 08:00–20:00. Dane z kryteriów akceptacji trzeba wstawić bezpośrednio do SQLite. Rezerwacje z seeda zaczynają się najwcześniej o 09:00 UTC, więc nie odróżnią reguły 06:00 od reguły 00:00.
5. **CI warsztatu** (`.github/workflows/rooms-ci.yml`) uruchamia tylko vitest dla frontendu i Playwright na danych przykładowych. Nie uruchamia testów .NET, testów Python ani projektu `api` w Playwright.

## rezerwo-app

### Ustalenia

| Plik | Symbol | Skutek zmiany |
|---|---|---|
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `RoomsController.List`, konstruktor `RoomsController(Db db)` | Jedyne miejsce, które buduje `GET /rooms`. Zapytanie czyta tylko `rooms` (filtr `officeId`, `is_active=1`), a filtr `equipment` działa w pamięci. Brak `TimeProvider` i strefy biura. Potrzebne są: wstrzyknięcie `TimeProvider`, `JOIN offices` (`o.time_zone`) i zliczanie dla sal po obu filtrach. |
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `RoomsController` (bez `[Authorize]`) | `GET /rooms` jest publiczne. `AdminRoomsController` ma `Authorize(Roles = "office_manager,admin")`, a `RoomsController` nie. Nowe pole łamie regułę 9 z `tickets/REZ-100.md`. |
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `file sealed record RoomRow` | Brak `time_zone` i licznika. Dapper mapuje wiersze przez konstruktor rekordu, więc rekord trzeba rozszerzyć. |
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `RoomsController.Availability` | Używa `FinanceWeek.LocalDay` i `FollowingMidnightUtc` (doba, nie tydzień). REZ-101 jej nie zmienia, ale to ta sama klasa i ten sam plik. Regresję wykryje `Lisbon_room_availability_resolves_office_time_zone`. |
| `api/src/Rezerwo.Api/Rooms/RoomModels.cs` | `Room` | Nowe pole zmienia kontrakt JSON `GET /rooms`. LSP (`findReferences`): `Room` jest używany tylko w `RoomsController.List`. `Office` i `RoomRequest` bez zmian. |
| `api/lib/Rezerwo.Finance.Weeks.dll` | `FinanceWeek.Bounds` | Już implementuje tydzień od 06:00, ale zwraca czas lokalny. Szczegóły w `.plans/REZ-101.md`. |
| `api/src/Rezerwo.Api/Rooms/OccupancyWindow.cs` | `OccupancyWindow.ForOffice` | Tydzień od poniedziałku 00:00. Używa go tylko `OccupancyWindowTests`. Użycie w REZ-101 przesunie granice o 6 godzin. |
| `api/tests/Rezerwo.Api.Tests/OccupancyWindowTests.cs` | `Office_local_midnight_rotates_the_bucket` | Sprawdza granicę o północy (`2026-12-13T23:00:00Z`). Zmiana `ForOffice` na 06:00 złamie test. Zmiana testu tylko po to, żeby przeszedł, łamie `AGENTS.md`. |
| `api/src/Rezerwo.Api/Maintenance/OccupancyCacheKey.cs` | `OccupancyCacheKey.ForOffice` | Klucz tygodnia od poniedziałku (epoka `2025-01-06`), tylko z `DateOnly`, czyli od 00:00. Klasa `internal`, bez odwołań. Dziś bez wpływu. Podłączona do licznika będzie niezgodna z regułą 06:00. |
| `api/src/Rezerwo.Api/Billing/BookingExportKey.cs` | `BookingExportKey.Build` | Tydzień ISO z lokalnej daty, czyli od 00:00. LSP: brak odwołań. Dziś bez wpływu. |
| `web/apps/admin/components/occupancy-caption.ts` | `occupancyCaption` | Podpis tygodnia od poniedziałku do niedzieli, bez godziny 06:00. Nikt go nie importuje. Użyty w przyszłym UI (REZ-100) pokaże złe granice. |
| `api/src/Rezerwo.Api/Program.cs` | `AddSingleton<TimeProvider>(TimeProvider.System)`, `AddControllers()` | `TimeProvider` już jest w DI. Brak własnych ustawień JSON. |
| `api/tests/Rezerwo.Api.Tests/ApiFactory.cs` | `ApiFactory.Clock` | `FakeTimeProvider` na `2026-12-01T09:00:00Z` (wtorek), osobna baza w katalogu tymczasowym. Seed powstaje przy pierwszym `CreateClient`, z czasem zegara z tej chwili. Zmiana zegara przed `CreateClient` przesuwa dane seeda. |
| `api/src/Rezerwo.Api/Infrastructure/SqliteExtensions.cs` | `SeedAsync` | Według agenta: 20 nadchodzących rezerwacji (sale 1–5, Warszawa, od 09:00 UTC) przy domyślnym zegarze wpada w bieżący tydzień Warszawy, a sale w Lizbonie mają 0. Test „dokładnych liczników” musi to uwzględnić albo użyć odizolowanych danych. |
| `api/src/Rezerwo.Api/Bookings/BookingService.cs` | `Create` (`outside_office_hours`) | Rezerwacja musi mieścić się w godzinach 08:00–20:00 czasu biura i trwać najwyżej 8 h. Przez API nie da się utworzyć rezerwacji o 06:00 ani takiej, która zaczyna się przed tygodniem i na niego nachodzi. |
| `api/src/Rezerwo.Api/Bookings/BookingService.cs` | `Create` (`minimum_notice`) | Porównuje start w strefie `Europe/Warsaw` z `now` w strefie biura. Dla Lizbony daje to przesunięcie o 1 h. Istniejąca usterka, istotna przy tworzeniu danych testowych przez API. |
| `api/src/Rezerwo.Api/Bookings/BookingService.cs`, `api/db/migrations/001_init.up.sql` | `starts_at_utc` | Kolumna `TEXT`, zapisywana z `DateTime` (`.UtcDateTime`). Porównanie jest tekstowe, więc granice trzeba przekazać jako `DateTime` w UTC, tak jak `Availability`. Schemat i indeks `ix_bookings_room_time` wystarczają. |
| `api/tests/Rezerwo.Api.Tests/HttpSmokeTests.cs` | `Seeded_http_endpoints_do_not_return_server_errors` | Oczekuje 200 z `/rooms`. Błąd nowego kodu (strefa czasowa, mapowanie `RoomRow`) da 500. |
| `api/tests/Rezerwo.Api.Tests/HttpSmokeTests.cs` | `Lisbon_room_availability_resolves_office_time_zone` | Czyta `/rooms?officeId=2` jako `JsonElement[]`. Nowe pole go nie złamie, ale test zależy od filtra `officeId` po dodaniu `JOIN`. |
| `api/tests/Rezerwo.Api.Tests/MaintenanceTests.cs` | `MaintenanceFactory` | Własna fabryka z `TimeProvider.System`, nie woła `/rooms`. Bez wpływu. Nie kopiować tego wzorca do REZ-101, bo zależy od bieżącej daty. |
| `web/packages/api-client/src/index.ts` | `ApiRoom`, `mapRoom`, `Room` | `mapRoom` kopiuje tylko znane pola, więc pomija nowe pole. Frontend bez zmian. Przyszłe UI musi rozszerzyć `ApiRoom` i `Room`. |
| `web/packages/api-client/src/index.test.ts` | `maps rooms and uses the seeded employee as the default user` | Mock bez nowego pola, asercja po `mapRoom`. Bez wpływu. Test nie przechodzi już dziś (`office: "1"`), z innego powodu. |
| `tickets/REZ-100.md` | reguły 6 i 9, „Później w tym story” | Reguła 6 (strefa biura) zgadza się z planem. Reguła 9 (dostęp) jest sprzeczna z publicznym `GET /rooms`. Zgodność z raportem jest zapowiedziana na później. |
| `tickets/REZ-101.md` | Wymagania | Nie definiuje granicy tygodnia ani nazwy pola. Reguła 06:00 pochodzi z OpenWiki, a nazwa pola z planu. |

### Przypuszczenia

| Plik | Symbol | Przypuszczenie |
|---|---|---|
| `api/src/Rezerwo.Api/Rooms/RoomModels.cs` | `Room.weekly_booking_count` | Nazwa w JSON pozostanie `weekly_booking_count`, tak jak `hourly_rate_minor`. Nie potwierdzono uruchomieniem. |
| `api/tests/Rezerwo.Api.Tests/ApiFactory.cs` | `FakeTimeProvider.AdjustTime` | Brak wywołań w repozytorium. Nie potwierdzono, że metoda istnieje w wersji 9.10.0 i pozwala cofnąć zegar. Może wystarczyć ustawienie zegara przed pierwszym `CreateClient`. |
| `api/src/Rezerwo.Api/Infrastructure/Db.cs` | format `DateTime` w `TEXT` | Microsoft.Data.Sqlite prawdopodobnie zapisuje `DateTime` jako `yyyy-MM-dd HH:mm:ss[.fffffff]`. Test, który wstawi `starts_at_utc` jako tekst ISO z `T` i `Z`, da złe wyniki na granicach. |
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `JOIN offices` | `INNER JOIN` ukryje salę z nieistniejącym `office_id`. Seed nie tworzy takich danych. |
| `api/src/Rezerwo.Api/Infrastructure/SqliteExtensions.cs` | `SeedAsync` przy innym zegarze | Zegar ustawiony na poniedziałek przed 06:00 przed startem aplikacji przesunie rezerwacje seeda do następnego tygodnia finansowego. Liczniki seeda będą wtedy inne. |
| — | tydzień ze zmianą czasu | Tydzień ma w UTC 167 albo 169 godzin, jeśli każdą granicę przelicza się osobno. Nie uruchomiono. |

## rezerwo-e2e

### Ustalenia

| Plik | Symbol | Skutek zmiany |
|---|---|---|
| `tests/api-rooms.spec.ts` | `GET /rooms zwraca uzgodniony zestaw pól sali` | Porównuje klucze każdej sali z listą 7 pól, jako pracownik (`X-User-Id: 1`). Pole widoczne dla pracownika złamałoby test. Przy decyzji 5 pracownik nie dostaje pola, więc test przechodzi bez zmian. Test nie sprawdza wartości licznika, więc granica 06:00 nie zmienia jego wyniku. |
| `playwright.config.ts` | projekt `api` | Powstaje tylko z ustawionym `REZERWO_API_URL`. CI tej zmiennej nie ustawia. |
| `README.md` | sekcja „API contract” | Opisuje test „exact field set of `GET /rooms`”. Przy zmianie kontraktu warto uzupełnić opis. |
| `tests/booking.spec.ts`, `tests/admin-rooms.spec.ts` | projekty `booking` i `admin` | Działają na danych przykładowych i nie czytają liczników. Bez wpływu. |
| `tests/fixtures/occupancy-response.ts` | `occupancyAt`, `occupancyResponse` | Granica w `2026-12-13T23:00:00Z`, czyli poniedziałek 00:00 w Warszawie. Pole `bookings_in_week`. Nikt go nie importuje. Według reguły 06:00 obie rezerwacje należą do poprzedniego tygodnia, więc fixture jest nieaktualny i może wprowadzać w błąd. |
| `tests/support/booking-summary.ts` | `ledgerBucket` | Poniedziałek z samej daty (00:00, UTC). Nikt go nie używa. Użyty w REZ-101 przesunie granice o 6 godzin. |
| `tests/fixtures/admin-kpi.json` | `nextGroupAt` | `2027-01-04T00:00:00+01:00`, czyli poniedziałek 00:00. Nikt go nie używa. |
| `tests/fixtures/finance-csv.ts`, `tests/fixtures/dashboard-calendar.ts`, `tests/fixtures/recurring-booking.ts` | `financeCsv`, `dashboardCalendar`, `weeklySeries` | Dane według dat, bez godziny. Nikt ich nie używa. Bez wpływu. |

### Przypuszczenia

| Plik | Symbol | Przypuszczenie |
|---|---|---|
| `tests/api-rooms.spec.ts` | brak sprawdzenia wartości | Test e2e nie wykryje złej granicy tygodnia. Granice trzeba sprawdzić w testach API w `rezerwo-app`. |
| `tests/fixtures/dashboard-calendar.ts` | `endDateInclusive: true` | Kalendarz panelu ma koniec tygodnia włącznie. Użyty z licznikiem da granice niezgodne z API (koniec wyłącznie). |
| `tests/fixtures/*` | wszystkie | Nieużywane fixtures wyglądają na przygotowane do przyszłego panelu office managera (REZ-100). Wszystkie zakładają granicę 00:00. |

## rezerwo-reports

### Ustalenia

| Plik | Symbol | Skutek zmiany |
|---|---|---|
| `definicje.md` | „Week”, „Bookings in a week” | Tydzień od poniedziałku 00:00 do końca niedzieli. Inne systemy mają dawać te same wyniki. Reguła 06:00 jest z tym sprzeczna. |
| `definicje.md` | „Field name in other systems” | Wymaga nazwy `bookings_in_week` w API i eksportach. Plan używa `weekly_booking_count`. |
| `raport_tygodniowy.py` | `_week_bounds` | Tydzień od 00:00 (`time.min`). Rezerwacje z poniedziałku od 00:00 do 05:59 raport liczy w nowym tygodniu, a API w poprzednim. Raport nie czyta API, więc zmiana w aplikacji nie zmienia jego działania. |
| `raport_tygodniowy.py` | `rows_for_report` | Bez `--tydzien` bierze lokalną datę bez godziny. W poniedziałek przed 06:00 raport pokaże nowy tydzień, a API poprzedni. Dotyczy obu biur. |
| `raport_tygodniowy.py` | `rows_as_json` | Klucz `bookings_in_week`. |
| `README.md` | opis `--tydzien` i pola JSON | Zgodny z kodem raportu, ale nazwa pola i domyślny tydzień różnią się od API. |
| `tests/test_raport.py` | `test_report_shows_new_week_at_0030_on_monday_office_time` | Wymaga nowego tygodnia o 00:30 w poniedziałek. Przejście raportu na 06:00 złamie asercję (wynik 1 zamiast 2). |
| `tests/test_raport.py` | `test_boundary_and_dst_week_end_are_local_boundaries` | Rezerwacje z poniedziałku 00:00 (zima i lato) mają być poza tygodniem. Przy regule 06:00 obie asercje `== 1` dadzą 2. |
| `tests/test_raport.py` | `test_json_export_uses_bookings_in_week` | Wymaga nazwy `bookings_in_week`. Zmiana nazwy w raporcie złamie test. |
| `tests/test_raport.py` | pozostałe testy | Rezerwacje poza oknem poniedziałek 00:00–06:00. Przechodzą przy obu regułach. |
| `exports/finance_partition.py`, `tests/test_export_contract.py` | `partition_key` | Bloki po 7 dni od `2025-01-06`, z samej daty. Używa go tylko test. Bez wpływu. |
| `sql/manager_digest.sql`, `sql/room_history.sql`, `sql/office_utilization.sql` | `cutoff`, `%W`, `date_trunc('week', ...)` | Tydzień według daty lokalnej (00:00). Tabele `room_occupancy_day` i `booking_fact` nie istnieją w schemacie aplikacji. `office_utilization.sql` ma składnię PostgreSQL. Nic ich nie wywołuje. |
| `exports/rolling_activity.py`, `sql/data_freshness.sql` | `last_week_activity`, `seen_last_week` | Ostatnie 7 dni, nie tydzień kalendarzowy. Bez wpływu. |

### Przypuszczenia

| Plik | Symbol | Przypuszczenie |
|---|---|---|
| `definicje.md`, `raport_tygodniowy.py` | reguła tygodnia | Właściciel raportu musi zdecydować, która reguła obowiązuje: 00:00 z `definicje.md` czy 06:00 z OpenWiki. `REZ-100` wymaga, aby licznik i raport się zgadzały. |
| `sql/*.sql` | `room_occupancy_day`, `booking_fact`, `room_source` | Mogą je wywoływać narzędzia spoza repozytoriów. Nie można tego potwierdzić. |
| `exports/finance_partition.py` | `partition_key` | Nazwa sugeruje tydzień finansowy. Jeśli eksport finansowy ma używać reguły 06:00, sama data nie wystarczy. |

## Decyzje do podjęcia (poza tym dokumentem)

Decyzje 1–4 z poprzedniej wersji mapy są w `.plans/REZ-101-clarifications.md`, sekcja `Decisions`. Nowe ustalenia wymagają decyzji, której tam nie ma:

5. Reguła 9 z `tickets/REZ-100.md` (dostęp tylko dla managera biura i administratora, także przez API) a publiczne `GET /rooms`. Rozstrzygnięte w decyzji 5: pole pokazuje się tylko administratorowi i office managerowi biura sali. W efekcie `rezerwo-e2e/tests/api-rooms.spec.ts` (pracownik, 7 pól) przechodzi bez zmian, a decyzja 3 zmieniła się na „bez zmian w teście e2e”.
