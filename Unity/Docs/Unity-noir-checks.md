# LOBO Unity • weryfikacja gałęzi rozwojowej

## Cloud
- Potwierdź zgodność identyfikatorów zagadek z GET /api/gm/catalog. Nie pobieraj rozwiązań głównych spraw.
- Uruchom testy Unity/Tools/SmokeTests, scripts/verify-unity-structure.mjs i testy hostingu oraz głosu.
- W przypadku dwóch nieudanych prób tego samego błędu zatrzymaj krok i zachowaj zanonimizowany log.

## Unity 6000.6.12f1 i przeglądarka
- Otwórz projekt lokalnie. Sprawdź Console oraz wygenerowane przez Unity metadane. Przetestuj zmianę modelu i cofnięcie w Tools/LOBO/PrefabSwapper.
- Z ekranu głównego otwórz Scenariusze. Wybierz Klucz od zsypu. Zachowaj źródło po zagadce, wznów zapis, wygraj i sprawdź start Testamentu w oranżerii z obniżonymi podejrzeniami.
- Akcja — sprawdź radio na obu krawędziach pola, pudło, 95% podejrzeń i wczytanie po użyciu. Przesłuchanie — zmień wybór przed konfrontacją, użyj dodatkowego czasu i wznów osobną rundę bez limitu.
- Pass & Play — przejdź koperty, umiejętności, sabotaż i remis. Sprawdź, czy wspólny dziennik skrywa gracza i rolę. Tego trybu nie zapisujemy na dysk.
- Firebase — w dwóch niezależnych sesjach sprawdź wejście kodem i linkiem, start od dwóch aktywnych osób, reconnect, ukrycie ról, głosowanie, wynik i odmowę akcji obserwatora.
- Po zakończeniu zmian wykonaj jeden build WebGL. Zanotuj sumę danych gracza (budżet 30 MiB), transfer po kompresji oraz Content-Type i Content-Encoding dla plików na Cloudflare.
- Sprawdź 1220 × 2278 i poziom PC, zmianę DPR bez przeładowania, brak obciętych kontrolek, napisy bez TTS, start audio po geście oraz brak wibracji na niewspieranym urządzeniu. Zmierz FPS na telefonie i PC.
- Scal dopiero po pozytywnych testach. Po publikacji porównaj identyfikator wydania i pliki z artefaktem main.
