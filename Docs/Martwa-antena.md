# LOBO • Martwa antena

## Punkt wyjścia

Publiczny manifest Cloudflare na początku prac wskazywał 8591a57, zgodnie z main. Brak otwartych PR przed rozpoczęciem. Starsze gałęzie zawierają też odpowiedniki zmian przeniesionych przez squash, eksperymenty AI Studio i poprzednie konfiguracje hostingu. Nie zastępuj nimi bieżącego klienta. W main są już zmiany terenu, oprawy i satyry z PR 31 i 32 oraz wcześniejszych prac.

Scena LOBO powstaje w czasie działania. LoboUnityShell łączy kod wielu części klasy, sterowanie UI Toolkit i cykl życia kamery. LoboDesk obsługuje również sieć. Testowa CaseSession w Tools/SmokeTests nie steruje grą. Poprzedni ekran pionowy powtarzał nawigację, opis i ilustrację, a w terenie lista dublowała wybór punktów. Przełączanie kamer w wycieczce po biurze nie jest wykonaniem czynności. Istniejące akta mają wspólny obieg czynności, stąd podobne tempo mimo różnic między trybami.

## Nowa sprawa lokalna

- LoboNightCase przechowuje stan, warunki działań i konsekwencje. Ten sam plik jest kompilowany w testach i grze.
- LoboNightStage ustawia osobną scenę stołu, oświetlenie, obrót przedmiotów, kadry i rekonstrukcję. Pliki źródłowe i licencje wymienia Assets/Resources/Art/Field/PROVENANCE.txt.
- LoboNightView steruje menu, zdarzeniami i zapisem. Nowy klucz lobo.night.v1 w PlayerPrefs jest oddzielony od starych zapisów. Wznowienie odtwarza ustalenia i fazę alarmu. Zdjęcia są buforowane wyłącznie w pamięci, bez wysyłania na serwer. Po odświeżeniu pozostają ich opisy. Raport nie trafia do publicznego rankingu.
- Publiczne akta obejmują 37 istniejących spraw. Tryby solo noir, akcji i przesłuchania korzystają z deterministycznego API. Pass & Play stosuje zasłonę i lokalne głosy. Kampania przechowuje postęp. Kooperacja, sabotaż i pozostałe pokoje korzystają z innego stanu Firebase. Nowa sprawa nie jest jeszcze konwersją tego katalogu.

## Kontrola przed wydaniem

1. Uruchom dotnet run --project Unity/Tools/SmokeTests i node scripts/verify-unity-structure.mjs.
2. Z zainstalowanymi firebase-tools, JDK i .NET 8 wykonaj Unity/Tools/RoomIntegration/run.sh. Test tworzy wyłącznie tymczasowe dane demo-lobo. Podmienia transport UnityWebRequest i serializację, wykonując kod REST obu graczy z gry. Odtworzenie klienta sprawdza sesję z ważnym tokenem, nie odzyskanie konta po jego wygaśnięciu. Wdrożenie reguł Firestore jest osobne od Cloudflare.
3. Uruchom node --import tsx --test src/lib/*.test.ts cloudflare/src/*.test.ts oraz node --test scripts/verify-unity-hosting.test.mjs cloudflare/scripts/deployment-secret-plan.test.mjs.
4. Pobierz artefakt WebGL z Actions dla sprawdzanego PR. Uruchom przez HTTP w /unity/. Skontroluj start, dotyk, obrót, alarm, powrót z menu, przesłuchanie, tablicę, kolejność i podpisanie raportu. Sprawdź zmianę orientacji i starsze akta.
5. Po wydaniu porównaj unity-build.json i pliki odtwarzacza z wydaniem dla SHA main. Sprawdź API bez wyświetlania danych sesji i kluczy.
