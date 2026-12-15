# REZ-101: Lista zmian w plikach

Ścieżki są podane względem katalogu głównego klonu warsztatowego.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomsController.cs`

Wstrzyknij `TimeProvider` do `RoomsController`. Pobierz strefę czasową biura przez projekcję `RoomRow`. Wyznacz granice tygodnia przez `FinanceWeek.Bounds(date, zone)`: od poniedziałku 06:00 czasu lokalnego włącznie do następnego poniedziałku 06:00 wyłącznie. Dla poniedziałku przed 06:00 przekaż datę z poprzedniego tygodnia. `Bounds` zwraca czas lokalny, więc przed porównaniem z `starts_at_utc` przelicz granice przez `TimeZoneInfo.ConvertTimeToUtc`. `FinanceWeek.LocalDay` zwraca `DateOnly`, a nie chwilę w UTC. Zaktualizuj istniejący typ odpowiedzi `Room` zwracany przez `List`.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomModels.cs`

Dodaj `weekly_booking_count` do `Room`. Nie zmieniaj typów używanych przez pozostałe trasy.

## Dodaj `repos/rezerwo-app/api/tests/Rezerwo.Api.Tests/WeeklyRoomCountTests.cs`

Użyj stałego zegara dla Warszawy i Lizbony. Sprawdź obie granice tygodnia, anulowane rezerwacje, liczniki zerowe i oba filtry sal.
