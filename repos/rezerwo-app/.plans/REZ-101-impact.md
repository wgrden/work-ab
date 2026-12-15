# REZ-101: Mapa wpływu zmiany początku tygodnia

Zmiana: REZ-101 wprowadza tydzień od poniedziałku 06:00 czasu lokalnego biura do następnego poniedziałku 06:00 (wyłącznie). Źródło: OpenWiki, `openwiki/week-policy.md`, sekcja `finance-week`. Dziś wszystkie istniejące definicje tygodnia w trzech repozytoriach zaczynają się w poniedziałek o 00:00.

Zakres sprawdzenia: `rezerwo-app`, `rezerwo-e2e`, `rezerwo-reports`, po kolei. Metody: wyszukiwanie tekstu (`grep`), czytanie plików, LSP (`findReferences`) dla symboli C#. Nie uruchamiałem testów. Kod się nie zmienił.

Oznaczenia:

- **Ustalenie**: wynika wprost z kodu, który przeczytałem.
- **Przypuszczenie**: wniosek, którego nie potwierdziłem uruchomieniem ani źródłem.

## Podsumowanie

1. Najpewniejsza awaria testu: `rezerwo-e2e/tests/api-rooms.spec.ts` sprawdza dokładny zestaw pól `GET /rooms`. Nowe pole `weekly_booking_count` złamie ten test, gdy uruchamia się projekt `api`.
2. Najważniejszy konflikt: `rezerwo-reports/definicje.md` definiuje tydzień od poniedziałku 00:00 i każe innym systemom dawać te same wyniki pod nazwą `bookings_in_week`. REZ-101 daje tydzień od 06:00 i pole `weekly_booking_count`. API i raport będą się różnić dla rezerwacji, które zaczynają się w poniedziałek między 00:00 a 06:00 czasu lokalnego.
3. CI warsztatu (`.github/workflows/rooms-ci.yml`) nie uruchamia testów .NET, testów Python w `rezerwo-reports` ani projektu `api` w Playwright. Żadna z powyższych różnic nie pojawi się w CI.

## rezerwo-app

### Ustalenia

| Plik | Symbol | Skutek zmiany |
|---|---|---|
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `RoomsController.List`, `RoomRow` | Główne miejsce zmiany. Zapytanie czyta tylko `rooms`, więc trzeba dodać `JOIN offices` i `time_zone`. Nowe granice tygodnia zmieniają wynik tylko tej trasy. |
| `api/src/Rezerwo.Api/Rooms/RoomModels.cs` | `Room` | Nowe pole zmienia odpowiedź JSON `GET /rooms`. LSP (`findReferences`): `Room` jest używany tylko w `RoomsController.List`. Inne trasy się nie zmieniają. |
| `api/lib/Rezerwo.Finance.Weeks.dll` | `FinanceWeek.Bounds` | Już implementuje tydzień od 06:00, ale zwraca czas lokalny. Szczegóły w `.plans/REZ-101.md`. |
| `api/src/Rezerwo.Api/Rooms/RoomsController.cs` | `RoomsController.Availability` | Używa `FinanceWeek.LocalDay` i `FollowingMidnightUtc` (doba, nie tydzień). REZ-101 tego nie zmienia, więc brak wpływu. |
| `api/src/Rezerwo.Api/Rooms/OccupancyWindow.cs` | `OccupancyWindow.ForOffice` | Tydzień od poniedziałku 00:00. LSP: używa go tylko `OccupancyWindowTests`. Brak wpływu, jeśli REZ-101 go nie użyje. Użycie go w REZ-101 da granice przesunięte o 6 godzin. |
| `api/tests/Rezerwo.Api.Tests/OccupancyWindowTests.cs` | `Office_local_midnight_rotates_the_bucket` | Sprawdza granicę o północy (`2026-12-13T23:00:00Z`). Zmiana `ForOffice` na 06:00 złamie ten test. |
| `api/src/Rezerwo.Api/Billing/BookingExportKey.cs` | `BookingExportKey.Build` | Tydzień ISO (`ISOWeek`) liczony z lokalnej daty, czyli od 00:00. LSP: brak odwołań poza definicją. Brak wpływu dziś. |
| `api/src/Rezerwo.Api/Bookings/RecurrenceSlot.cs` | `RecurrenceSlot.NextWeeklyOccurrence` | Dodaje 7 dni do daty. Nie zależy od początku tygodnia. LSP: brak odwołań. Brak wpływu. |
| `api/tests/Rezerwo.Api.Tests/HttpSmokeTests.cs` | `Seeded_http_endpoints_do_not_return_server_errors`, `Lisbon_room_availability_resolves_office_time_zone` | Oba wywołują `GET /rooms` i oczekują 200. Błąd w nowym liczeniu (na przykład w `JOIN` albo strefie czasowej) złamie oba testy. |
| `api/tests/Rezerwo.Api.Tests/ApiFactory.cs` | `ApiFactory.Clock` | `FakeTimeProvider` na `2026-12-01T09:00:00Z` (wtorek). Nowe testy granic muszą ustawić zegar. Istniejące testy nie zależą od tygodnia. |
| `web/packages/api-client/src/index.ts` | `mapRoom`, `ApiRoom`, `Room` | `mapRoom` kopiuje tylko wybrane pola, więc ignoruje `weekly_booking_count`. Frontend się nie zmienia. |
| `web/packages/api-client/src/index.test.ts` | test `maps rooms and uses the seeded employee as the default user` | Mock odpowiedzi nie ma nowego pola, a `mapRoom` go nie przepisuje. Brak wpływu. Ten test nie przechodzi już dziś (`office: "1"`), z innego powodu. |

### Przypuszczenia

| Plik | Symbol | Przypuszczenie |
|---|---|---|
| `api/src/Rezerwo.Api/Rooms/RoomModels.cs` | `Room.weekly_booking_count` | Nazwa w JSON zostanie `weekly_booking_count`. `Program.cs` wywołuje `AddControllers()` bez własnych ustawień JSON, a `rezerwo-e2e/tests/api-rooms.spec.ts` oczekuje dziś `hourly_rate_minor` w tej samej postaci. Nie uruchomiłem API, żeby to potwierdzić. |
| `api/src/Rezerwo.Api/Billing/BookingExportKey.cs` | `BookingExportKey.Build` | Jeśli eksport rozliczeń ma używać „tygodnia finansowego”, to powinien też zaczynać się o 06:00. Klasa jest dziś nieużywana, więc nie wiem, jakie ma być jej przeznaczenie. |

## rezerwo-e2e

### Ustalenia

| Plik | Symbol | Skutek zmiany |
|---|---|---|
| `tests/api-rooms.spec.ts` | test `GET /rooms zwraca uzgodniony zestaw pól sali` | Sprawdza dokładną listę kluczy sali (7 pól). `weekly_booking_count` złamie test. Test działa tylko w projekcie `api`, czyli gdy ustawiono `REZERWO_API_URL` (`playwright.config.ts`). CI tej zmiennej nie ustawia. |
| `tests/booking.spec.ts`, `tests/admin-rooms.spec.ts` | projekty `booking` i `admin` | Działają na przykładowych danych frontendu (`README.md`). Nie liczą tygodni. Brak wpływu. |
| `tests/fixtures/occupancy-response.ts` | `occupancyAt`, `occupancyResponse` | Granica w `2026-12-13T23:00:00Z`, czyli poniedziałek 00:00 w Warszawie. Żaden spec go nie importuje. Brak wpływu dziś. Według reguły 06:00 te dane są błędne, bo obie rezerwacje należą do tego samego, poprzedniego tygodnia. |
| `tests/support/booking-summary.ts` | `ledgerBucket` | Wylicza poniedziałek z daty, bez godziny. Żaden spec go nie importuje. Brak wpływu dziś. |
| `tests/fixtures/admin-kpi.json` | `nextGroupAt` | Następna grupa od `2027-01-04T00:00:00+01:00`, czyli poniedziałek 00:00, w numeracji tygodni ISO. Żaden spec go nie używa. Brak wpływu dziś. |
| `tests/fixtures/finance-csv.ts` | `financeCsv` | Wiersze według daty poniedziałku. `requestedDate` to czwartek, więc reguła 00:00 i reguła 06:00 dają tu ten sam tydzień. Żaden spec go nie importuje. |
| `tests/fixtures/dashboard-calendar.ts`, `tests/fixtures/recurring-booking.ts` | `dashboardCalendar`, `weeklySeries` | Pierwszy dzień tygodnia i powtórzenia co 7 dni, bez godziny. Żaden spec ich nie importuje. Brak wpływu. |

### Przypuszczenia

| Plik | Symbol | Przypuszczenie |
|---|---|---|
| `tests/fixtures/*`, `tests/support/booking-summary.ts` | wszystkie | Nieużywane fixtures wyglądają na przygotowane do przyszłych testów panelu office managera (REZ-100). Jeśli ktoś użyje ich do testów REZ-101, wprowadzą granicę 00:00 zamiast 06:00. |

## rezerwo-reports

### Ustalenia

| Plik | Symbol | Skutek zmiany |
|---|---|---|
| `definicje.md` | sekcje `Week`, `Bookings in a week`, `Field name in other systems` | Tydzień od poniedziałku 00:00. Inne systemy mają dawać te same wyniki i nazywać pole `bookings_in_week`. REZ-101 (06:00, `weekly_booking_count`) jest z tym niezgodny w obu punktach. |
| `raport_tygodniowy.py` | `_week_bounds`, `rows_for_report` | Liczy tydzień od 00:00 czasu lokalnego. Dla rezerwacji od poniedziałku 00:00 do 05:59 raport i API dadzą różne tygodnie. Raport się nie zmienia, jeśli REZ-101 go nie dotyka. |
| `raport_tygodniowy.py` | `rows_as_json` | Pole JSON to `bookings_in_week`, a w API będzie `weekly_booking_count`. |
| `tests/test_raport.py` | `test_report_shows_new_week_at_0030_on_monday_office_time`, `test_boundary_and_dst_week_end_are_local_boundaries` | Wymagają granicy o północy. Przejście raportu na 06:00 złamie oba testy. Bez zmiany raportu przechodzą. |
| `tests/test_raport.py` | `test_json_export_uses_bookings_in_week` | Wymaga nazwy `bookings_in_week`. Zmiana nazwy w raporcie złamie ten test. |
| `exports/finance_partition.py` | `partition_key` | Bloki po 7 dni od `2025-01-06` (poniedziałek), według daty bez godziny. Nie zależy od godziny 06:00. Brak wpływu. |
| `exports/rolling_activity.py` | `last_week_activity` | Ostatnie 7 dni od `now`, a nie tydzień kalendarzowy. Brak wpływu. |
| `sql/data_freshness.sql` | `seen_last_week` | Ostatnie 7 dni. Brak wpływu. |
| `sql/manager_digest.sql`, `sql/room_history.sql`, `sql/office_utilization.sql` | `date_from`, `period` (`%W`), `period_start` (`date_trunc('week', ...)`) | Tydzień według daty lokalnej, czyli od 00:00. Używają tabel `room_occupancy_day`, `booking_fact` i `room_source`, których nie ma w migracjach `rezerwo-app`. Nic w trzech repozytoriach nie odwołuje się do tych plików. |

### Przypuszczenia

| Plik | Symbol | Przypuszczenie |
|---|---|---|
| `sql/*.sql` | wszystkie | Pliki SQL dotyczą innego źródła danych (`office_utilization.sql` ma składnię PostgreSQL). Jeśli ich wyniki pokazuje się obok API, różnica 00:00 i 06:00 będzie widoczna. Nie wiem, gdzie się ich używa. |
| `definicje.md` | `Bookings in a week` | Raport i API mogą liczyć dwie różne metryki: tydzień operacyjny (00:00) i tydzień finansowy (06:00). Wtedy różne nazwy pól mogą być celowe. Nie mam źródła, które to potwierdza. |

## Decyzje do podjęcia (poza tym dokumentem)

Rozstrzygnięte w `.plans/REZ-101-clarifications.md`, sekcja `Decisions`.

1. Czy `GET /rooms` ma być zgodny z `definicje.md` (00:00, `bookings_in_week`), czy z OpenWiki (06:00)? `AGENTS.md` wskazuje OpenWiki jako jedyne źródło reguły tygodnia, a `definicje.md` wymaga zgodności z raportem.
2. Nazwa pola: `weekly_booking_count` (`.plans/REZ-101.md`) czy `bookings_in_week` (`definicje.md`)? Ticket `tickets/REZ-101.md` nie podaje nazwy.
3. Kto aktualizuje `rezerwo-e2e/tests/api-rooms.spec.ts`, gdy API dostanie nowe pole? `rezerwo-e2e/AGENTS.md` zabrania zmian domenowych w tym repozytorium, ale zmiana listy oczekiwanych pól to zmiana testu, nie domeny.
4. Czy CI ma uruchamiać testy .NET i Python? Dziś nie sprawdza żadnej zmiany z tej mapy.
