# REZ-101: Lista zmian w plikach

Ścieżki są podane względem katalogu głównego klonu warsztatowego.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomsController.cs`

Wstrzyknij `TimeProvider` do `RoomsController` (konstruktor ma teraz tylko `Db db`). Pobierz strefę czasową biura przez projekcję `RoomRow`: dodaj `JOIN offices` i pole `time_zone`, tak jak w `Availability`. Wyznacz granice tygodnia przez `FinanceWeek.Bounds(date, zone)`: od poniedziałku 06:00 czasu lokalnego włącznie do następnego poniedziałku 06:00 wyłącznie. Gdy lokalna godzina jest przed 06:00, przekaż datę z dnia poprzedniego. `Bounds` zwraca czas lokalny, więc przed porównaniem z `starts_at_utc` przelicz granice przez `TimeZoneInfo.ConvertTimeToUtc` i przekaż je jako `DateTime` w UTC, tak jak `Availability`. `FinanceWeek.LocalDay` zwraca `DateOnly`, a nie chwilę w UTC. Nie używaj `OccupancyWindow.ForOffice`: liczy tydzień od poniedziałku 00:00.

Dostęp (reguła 9 z `tickets/REZ-100.md`): odczytaj z `User` claim `ClaimTypes.Role` i `office_id`, które ustawia `DevAuthenticationHandler`. Licznik dostaje sala, gdy rola to `admin` albo gdy rola to `office_manager` i biuro sali jest biurem użytkownika. Dla pozostałych sal ustaw `null`. Nie dodawaj `[Authorize]` do `RoomsController`, bo lista sal ma zostać dostępna dla wszystkich. Zaktualizuj istniejący typ odpowiedzi `Room` zwracany przez `List`.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomModels.cs`

Dodaj do `Room` parametr `int? weekly_booking_count` z atrybutem `[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`. Dzięki temu `null` nie trafia do JSON. LSP pokazuje odwołania do `Room` tylko w `RoomsController.List`, więc zmiana dotyczy tylko `GET /rooms`. Nie zmieniaj typów używanych przez pozostałe trasy.

## Dodaj `repos/rezerwo-app/api/tests/Rezerwo.Api.Tests/WeeklyRoomCountTests.cs`

Użyj stałego zegara dla Warszawy i Lizbony. Sprawdź obie granice tygodnia (poniedziałek 06:00 czasu lokalnego), zegar w poniedziałek przed 06:00, anulowane rezerwacje, liczniki zerowe i oba filtry sal. Rezerwacje na granicach wstaw bezpośrednio do SQLite, bo `POST /bookings` odrzuca godziny poza 08:00–20:00.

Sprawdź dostęp przez nagłówek `X-User-Id`: administrator (`9`) widzi licznik przy salach obu biur, office manager Warszawy (`7`) tylko przy salach Warszawy, a pracownik (`1`) i żądanie bez nagłówka nie dostają pola.

## Bez zmian

- `repos/rezerwo-e2e/tests/api-rooms.spec.ts`: test wywołuje `GET /rooms` jako pracownik (`X-User-Id: 1`), więc nadal oczekuje 7 pól. Pilnuje, że pracownik nie widzi licznika.
- `rezerwo-reports`: raport liczy tydzień od 00:00 i ma osobną definicję w `definicje.md`.
- `OccupancyWindow.ForOffice`, `OccupancyCacheKey`, `BookingExportKey`, `occupancy-caption.ts`, nieużywane fixtures w `rezerwo-e2e`.
- CI warsztatu.

Szczegóły: `.plans/REZ-101-impact.md` i `.plans/REZ-101-clarifications.md`.
