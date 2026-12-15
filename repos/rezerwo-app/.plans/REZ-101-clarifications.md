# REZ-101: Ustalenia

Źródła: `.plans/REZ-101.md`, `.plans/REZ-101-impact.md`, `tickets/REZ-100.md`, OpenWiki (`openwiki/week-policy.md`, sekcja `finance-week`).
Decyzje przyjął uczestnik na podstawie rekomendacji z mapy wpływu.

## Decisions

1. **Tydzień w `GET /rooms` zaczyna się w poniedziałek o 06:00 czasu lokalnego biura.**
   Powód: `AGENTS.md` wskazuje OpenWiki jako jedyne źródło reguły tygodnia, a strona `finance-week` podaje 06:00. `rezerwo-reports/definicje.md` (00:00) opisuje metrykę raportu, a nie regułę tygodnia finansowego.
2. **Pole w API nazywa się `weekly_booking_count`.**
   Powód: `definicje.md` każe używać nazwy `bookings_in_week` dla tej samej metryki co raport. Metryka REZ-101 ma inne granice (06:00 zamiast 00:00), więc ta sama nazwa sugerowałaby te same liczby.
3. **REZ-101 nie zmienia `rezerwo-e2e/tests/api-rooms.spec.ts`.** (Zmiana względem poprzedniej wersji: wcześniej test miał dostać nowe pole.)
   Powód: po decyzji 5 pracownik nie dostaje `weekly_booking_count`. Test wywołuje `GET /rooms` jako użytkownik `1` (rola `employee`), więc nadal oczekuje 7 pól i nadal przechodzi. Test pilnuje teraz, że pracownik nie widzi licznika.
4. **REZ-101 nie zmienia CI warsztatu (`.github/workflows/rooms-ci.yml`).**
   Powód: CI należy do repozytorium warsztatu i uruchamia grader. Testy .NET uruchamiamy lokalnie przez `./check.sh api`, a testy raportów przez `pytest` w `rezerwo-reports`.
5. **`weekly_booking_count` w `GET /rooms` widzi tylko administrator (dla każdej sali) i office manager (dla sal swojego biura).** Dla pozostałych użytkowników pole nie występuje w JSON.
   Powód: Story 1 w `tickets/REZ-100.md` odwołuje się do reguły 9: „Liczniki i statystyki sali widzi tylko office manager biura, w którym jest sala, oraz administrator. Pracownik ich nie widzi. Dotyczy to także odczytu przez API”. `RoomsController` nie ma `[Authorize]`, a `DevAuthenticationHandler` daje claims `ClaimTypes.Role` i `office_id`, więc warunek da się sprawdzić w `RoomsController.List`.
   Odrzucone opcje: osobna trasa w `admin/rooms` (brak tam `GET`, a `Authorize(Roles = "office_manager,admin")` nie ogranicza managera do jego biura; plan i ticket wskazują `GET /rooms`) oraz odłożenie reguły 9 (Story 1 wprost ją przywołuje, więc licznik trafiłby do pracowników).

## Acceptance criteria (refined)

- Dla administratora `GET /rooms` zwraca `weekly_booking_count` dla każdej aktywnej sali, liczony od poniedziałku 06:00 (włącznie) do następnego poniedziałku 06:00 (wyłącznie) w strefie czasowej biura sali.
- Dla office managera `GET /rooms` zwraca `weekly_booking_count` tylko dla sal jego biura (`office_id` z claim). Sale innego biura są na liście, ale bez tego pola.
- Dla pracownika i dla żądania bez `X-User-Id` odpowiedź nie zawiera `weekly_booking_count`. Lista sal i pozostałe pola się nie zmieniają.
- Rezerwacja potwierdzona, która zaczyna się w poniedziałek między 00:00 a 05:59 czasu lokalnego, należy do poprzedniego tygodnia.
- Sala bez pasujących rezerwacji ma `weekly_booking_count: 0` (dla uprawnionego użytkownika), a nie brak pola.
- `rezerwo-e2e/tests/api-rooms.spec.ts` przechodzi bez zmian (7 pól dla pracownika).
- `HttpSmokeTests` nadal przechodzą.
- `./check.sh api` przechodzi lokalnie.
- Testy w `rezerwo-reports` przechodzą bez zmian (`pytest`).

## Out of scope

- Zmiana `rezerwo-reports/raport_tygodniowy.py`, `definicje.md` i plików SQL w `rezerwo-reports`.
- Zmiana `OccupancyWindow.ForOffice`, `OccupancyCacheKey`, `BookingExportKey`, `occupancy-caption.ts` i nieużywanych fixtures w `rezerwo-e2e/tests/fixtures/`.
- Zmiana `rezerwo-e2e/tests/api-rooms.spec.ts`.
- Zmiana CI warsztatu.
- Frontend: `mapRoom` pomija nowe pole.
- Usterka `minimum_notice` w `BookingService.Create` (strefa Warszawy zamiast strefy biura). Do osobnego zgłoszenia.

## Assumptions

- Raport (tydzień od 00:00) i API (tydzień od 06:00) celowo liczą różne metryki. Żadne źródło tego nie potwierdza. `REZ-100` zapowiada zgodność licznika z raportem jako późniejszy krok Story 1. Należy to potwierdzić z właścicielem `definicje.md`.
- Nazwa `weekly_booking_count` w JSON pozostaje bez zmian, bo `AddControllers()` nie ma własnych ustawień JSON. Do potwierdzenia testem HTTP.
- Pominięcie pola w JSON działa przez `int?` z `[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` na parametrze rekordu `Room`. Do potwierdzenia testem HTTP.
- `GET /rooms` bez `X-User-Id` nadal zwraca 200, bo `RoomsController` nie ma `[Authorize]`. Do potwierdzenia testem HTTP.
