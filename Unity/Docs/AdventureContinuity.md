# Adventure 3D – czytelność, odporność i płynność

Kolejny pakiet po atlasie. Zachowuje systemy Kluski, śledztwa, nawigację, fabułę, oba filmy i dotychczasowe głosy. Bez dodatkowych ciężkich modeli, płatnych usług ani nowych zależności.

## Obraz i animacja
- W testowym finale #115 kamera po przerywniku ujawniła ogromne, nakładające się litery urzędu. Przyczyną był tekst z materiałem LegacyRuntime (bez poprawnego testu głębi), odświeżanie znaków wyłącznie w symulacji oraz dziedziczenie skali kostki przez wyświetlacz kolejki. Jeden wspólny materiał tekstu świata respektuje głębię i przezroczystość glifów; orientacja tablic jest odświeżana **po** rzeczywistej kamerze także podczas dialogu i filmu. Ekran kolejki korzysta z niezależnej skali. Brak zmian w ekranowych napisach i fabule.
- Cienie kontaktowe Asi i Kluski pozostają zawsze dostępne, mieszkańcy są wybierani od najbliższych, zamiast według kolejności tworzenia. Ten sam limit 5/10 lokalnych cieni i zapytań o podłoże. Nie ingeruje w pozycję obiektu ani fizykę.

## Ciągłość gry i jakość obrazu
- Pierwotny zapis `lobo.adventure.v1` i schemat v1 bez zmian. Każdy zmieniony zapis ma lokalną kopię bieżącej generacji z kontrolą przypadkowego uszkodzenia (nie szyfrowanie ani chmura); jeżeli główny JSON jest nieczytelny, próba odczytu kopii, bez cofania do starej rozgrywki po „Nowa przygoda”. Przy utracie fokusu/pauzie sterowanie zerowane, aktualny postęp zapisywany. Nie jest to ochrona przed wyczyszczeniem całej pamięci przeglądarki.
- Opcje obrazu rozróżniają żądany profil oraz rzeczywisty profil po adaptacji; podają próbkę FPS z ostatniego okna rzeczywistej rozgrywki. Brak próbki oznacza brak wyniku, nie domyślną liczbę. Okna pauzy i filmu nie mieszają się z pomiarem rozgrywki.

## Bramka jakości przed wydaniem
- Testy Node, C# i Unity WebGL oraz rzeczywisty smoke (mapa, sterowanie, dialog, zapis i kontynuacja).
- `LOBO_BACKUP_PROBE=1 node scripts/smoke-unity-browser.mjs` na **izolowanej** kopii prawdziwego buildu: zbierz oba tropy, zapisz, uszkodź tylko główny JSON w testowej pamięci, wczytaj i sprawdź oba tropy i pozycję. Nigdy nie dotykaj zapisu rzeczywistego gracza.
- Porównanie kadrów finału #115 i nowego przed/po dwóch filmach; poprawne, czytelne tablice w ruchu, uniknięcie tekstu przez ściany, brak różowych materiałów. `LOBO_FILM_CASE=ending`, powtórzyć też Bombla i sklep. Rzeczywista jakość i pomiar FPS w opcjach – potwierdzić na posiadanym sprzęcie, nie deklarować fizycznego telefonu na podstawie emulatora.
- Zgodność z limitem WebGL 30 MiB data, 200 plików i 64 MiB ZIP; produkcja wyłącznie po zielonych kontrolach i potwierdzonych sumach Cloudflare.
