# REZ-101: Lista zmian w plikach

Ścieżki są podane względem katalogu głównego klonu warsztatowego.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomsController.cs`

Wstrzyknij `TimeProvider` do `RoomsController` (konstruktor ma teraz tylko `Db db`). Pobierz strefę czasową biura przez projekcję `RoomRow`: dodaj `JOIN offices` i pole `time_zone`, tak jak w `Availability`. Wyznacz granice tygodnia przez `FinanceWeek.Bounds(date, zone)`: od poniedziałku 06:00 czasu lokalnego włącznie do następnego poniedziałku 06:00 wyłącznie. Gdy lokalna godzina jest przed 06:00, przekaż datę z dnia poprzedniego. `Bounds` zwraca czas lokalny, więc przed porównaniem z `starts_at_utc` przelicz granice przez `TimeZoneInfo.ConvertTimeToUtc` i przekaż je jako `DateTime` w UTC, tak jak `Availability`. `FinanceWeek.LocalDay` zwraca `DateOnly`, a nie chwilę w UTC. Nie używaj `OccupancyWindow.ForOffice`: liczy tydzień od poniedziałku 00:00. Zaktualizuj istniejący typ odpowiedzi `Room` zwracany przez `List`.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomModels.cs`

Dodaj `weekly_booking_count` do `Room`. LSP pokazuje odwołania do `Room` tylko w `RoomsController.List`, więc zmiana dotyczy tylko `GET /rooms`. Nie zmieniaj typów używanych przez pozostałe trasy.

## Dodaj `repos/rezerwo-app/api/tests/Rezerwo.Api.Tests/WeeklyRoomCountTests.cs`

Użyj stałego zegara dla Warszawy i Lizbony. Sprawdź obie granice tygodnia (poniedziałek 06:00 czasu lokalnego), zegar w poniedziałek przed 06:00, anulowane rezerwacje, liczniki zerowe i oba filtry sal.

## Zmień `repos/rezerwo-e2e/tests/api-rooms.spec.ts`

Dodaj `weekly_booking_count` do listy oczekiwanych pól sali. Lista jest posortowana, więc nowe pole jest na jej końcu. Bez tej zmiany test w projekcie `api` przestanie przechodzić. Decyzja: `.plans/REZ-101-clarifications.md`.

## Bez zmian

`rezerwo-reports` (raport liczy tydzień od 00:00 i ma osobną definicję w `definicje.md`), `OccupancyWindow.ForOffice`, `BookingExportKey`, nieużywane fixtures w `rezerwo-e2e` oraz CI warsztatu. Szczegóły: `.plans/REZ-101-impact.md`.
