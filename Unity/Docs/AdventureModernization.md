# Adventure 3D – następny pakiet jakości

Punkt odniesienia: Main b8e60a618a6d6a9cc046d101810d5fea8deb355c (#117), drzewo
0ebee9280606732ef3f85c8d5c866756fc802a1f. Rozwijamy istniejący osobny tryb Unity
Adventure, nie zastępujemy Tajnych Akt, historii, mapy, zapisu ani oryginalnego
filmu odtwarzanego przy rozpoczęciu nowej gry. Film menu pozostaje samodzielny.

Kierunek: nocne wrocławskie blokowisko, rozpoznawalne postacie i detale,
kontrast chłodnego osiedla z ciepłymi oknami i czytelnym papierowo-ceglanym
interfejsem. Humor wynika z mieszkańców i sytuacji, nie z liczby obiektów.

Zakres prac i kryteria odbioru:
- Bohaterowie: nieznacznie smuklejsza Asia, naturalna Kluska, zachowane rig,
  animacje, mechaniki i podparcie stóp. Porównanie geometrii i ujęć przed/po.
- Świat: rzeczywiste nowe lub ulepszone siatki, tekstury i materiały; zachowanie
  dostępności dróg, drzwi, zadań, cieni i kolizji. Ograniczony koszt renderowania.
- Menu, opcje i dialogi: jedna spójna czytelna hierarchia i wygląd, warianty
  pionowe i poziome, niezasłaniające gry; piśmiennicza polszczyzna, rzeczywiste
  ustawienia obrazu i sterowania.
- Interakcje: nie zmieniamy logiki dowodów, zapisu ani działających głosów;
  naturalniejsze reakcje, tylko istniejące nagrania lub poprawnie wygenerowane
  przez AI Voice Generator, brak systemowej syntezy nowych kwestii.
- CI: fizyczny ruch do tego samego progu x < -3.85. Wolny renderer może potrzebować
  więcej czasu, lecz zatrzymanie postępu, zablokowany modal lub nieprawidłowa
  pozycja nadal powodują błąd testu. Osobne regresje dla wolnego i zablokowanego ruchu.

Budżety opublikowanego gracza: Unity .data < 30 MiB, do 200 plików,
ZIP < 64 MiB. Wersja WebGL #117 ma 29 617 440 bajtów .data. Ulepszenia
muszą się zmieścić w pozostałym budżecie. Wymagamy trzech kontroli PR,
sprawdzenia rzeczywistego przebiegu, porównania kadrów i czterech kontroli
produkcyjnych oraz zgodności sum SHA-256 manifestu i ZIP przed publikacją
na Cloudflare. Test wydajności przeglądarki programowej nie zastępuje testu
na fizycznym telefonie.
