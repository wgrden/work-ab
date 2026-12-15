# REZ-101: Ustalenia

Źródła: `.plans/REZ-101.md`, `.plans/REZ-101-impact.md`, OpenWiki (`openwiki/week-policy.md`, sekcja `finance-week`).
Decyzje przyjął uczestnik na podstawie rekomendacji z mapy wpływu.

## Decisions

1. **Tydzień w `GET /rooms` zaczyna się w poniedziałek o 06:00 czasu lokalnego biura.**
   Powód: `AGENTS.md` wskazuje OpenWiki jako jedyne źródło reguły tygodnia, a strona `finance-week` podaje 06:00. `rezerwo-reports/definicje.md` (00:00) opisuje metrykę raportu, a nie regułę tygodnia finansowego.
2. **Pole w API nazywa się `weekly_booking_count`.**
   Powód: `definicje.md` każe używać nazwy `bookings_in_week` dla tej samej metryki co raport. Metryka REZ-101 ma inne granice (06:00 zamiast 00:00), więc ta sama nazwa sugerowałaby te same liczby.
3. **Implementacja REZ-101 aktualizuje `rezerwo-e2e/tests/api-rooms.spec.ts`.** Do listy oczekiwanych pól dochodzi `weekly_booking_count`.
   Powód: test sprawdza dokładny zestaw pól `GET /rooms`, więc bez tej zmiany przestanie przechodzić. To zmiana kontraktu testu, a nie zmiana domenowa, więc nie łamie `rezerwo-e2e/AGENTS.md`.
4. **REZ-101 nie zmienia CI warsztatu (`.github/workflows/rooms-ci.yml`).**
   Powód: CI należy do repozytorium warsztatu i uruchamia grader. Testy .NET uruchamiamy lokalnie przez `./check.sh api`, a testy raportów przez `pytest` w `rezerwo-reports`.

## Acceptance criteria (refined)

- `GET /rooms` zwraca `weekly_booking_count` dla każdej aktywnej sali, liczony od poniedziałku 06:00 (włącznie) do następnego poniedziałku 06:00 (wyłącznie) w strefie czasowej biura.
- Rezerwacja potwierdzona, która zaczyna się w poniedziałek między 00:00 a 05:59 czasu lokalnego, należy do poprzedniego tygodnia.
- `rezerwo-e2e/tests/api-rooms.spec.ts` oczekuje 8 pól, w tym `weekly_booking_count`.
- `HttpSmokeTests` nadal przechodzą.
- `./check.sh api` przechodzi lokalnie.
- Testy w `rezerwo-reports` przechodzą bez zmian (`pytest`).

## Out of scope

- Zmiana `rezerwo-reports/raport_tygodniowy.py`, `definicje.md` i plików SQL w `rezerwo-reports`.
- Zmiana `OccupancyWindow.ForOffice`, `BookingExportKey` i nieużywanych fixtures w `rezerwo-e2e/tests/fixtures/`.
- Zmiana CI warsztatu.
- Frontend: `mapRoom` pomija nowe pole.

## Assumptions

- Raport (tydzień od 00:00) i API (tydzień od 06:00) celowo liczą różne metryki. Żadne źródło tego nie potwierdza. Należy to potwierdzić z właścicielem `definicje.md`. Jeśli metryki mają być takie same, potrzebny jest osobny ticket na wyrównanie raportu albo API.
- Nazwa `weekly_booking_count` w JSON pozostaje bez zmian, bo `AddControllers()` nie ma własnych ustawień JSON. Do potwierdzenia testem HTTP w REZ-101.
