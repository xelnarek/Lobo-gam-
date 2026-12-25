# LOBO — dwie osobne produkcje

## Architektura
- Po inicjalizacji Unity ekran wyboru produkcji; link `?room=CODE` prowadzi od razu do istniejącego multiplayera.
- „Tajne Akta” uruchamia dotychczasowe menu, kampanię i multiplayer. „Przygoda 3D” ma własny ekran startu/wznowienia i własny zapis `lobo.adventure.v1`; po wyjściu wraca do wyboru.
- Pierwszy rozdział nie powinien wymagać sieci, Firebase ani generatywnego API. Nie kopiować punktacji i mechanik kart śledztwa do przygody.
- Docelowo wydzielić osobną scenę i komponenty: AdventurePlayer, AdventureCompanion, AdventureInteraction, AdventureObjective, AdventureSave. Nie duplikować głównego klienta ani trzymać dwóch aktywnych światów.
- Zasoby przygody ładować na żądanie (w kolejnych etapach AssetBundles/Addressables), zwalniać po opuszczeniu. Budżet danych WebGL pozostaje 30 MiB, rozdzielczość i cienie adaptacyjne, tekstury do 1K dla typowych obiektów.

## Rozgrywka
1. Rozdział „Martwa Antena”: wejście do stacji, bezpiecznik, awaria prądu, tropienie przez Kluskę, fizyczne nastawienie radia 98,4 MHz, otwarcie archiwum. Zrozumiałe cele bez formularzy.
2. Kluska ma śledzić Joannę, ostrzegać i wywęszyć rzeczy; gracz decyduje, czy zbadać trop, bez automatycznego rozwiązania. Animacje miałyby obejmować chód, bieg, węszenie, siad i reakcję.
3. Dwa warianty zakończenia: ujawnić nagranie lub chronić informatora. Każdy zmienia kolejną lokalizację/dialog. Humor sytuacyjny, np. absurdalne regulaminy stacji.
4. Najpierw pełny 10–15-minutowy rozdział, potem kolejny. Bez sztucznego wydłużania przez powielanie kliknięć.

## Zasoby: tylko darmowe i z udokumentowaną licencją
- [Quaternius Ultimate Modular Women](https://quaternius.com/packs/ultimatemodularwomen.html) — CC0, rig i 24 animacje. Alternatywa dla modelu Joanny, jeśli obecny model nie ma jasnych praw do dystrybucji.
- [Quaternius Zombie Apocalypse Kit](https://quaternius.com/packs/zombieapocalypsekit.html) — CC0, zawiera 2 psy; dobra alternatywa dla pakietu wymagającego ręcznego importu z Asset Store. Przed wyborem sprawdzić sylwetkę, animacje i materiały; dostosować kolorystykę.
- [Poly Haven Hangar Concrete Floor](https://polyhaven.com/a/hangar_concrete_floor), [Worn Brick Wall](https://polyhaven.com/a/worn_brick_wall), [Old Depot HDRI](https://polyhaven.com/a/old_depot) — CC0, materiały i światło industrialne; pobierać tylko potrzebne mapy/rozdzielczości, nie całe paczki.
- [Quaternius Downtown City MegaKit](https://quaternius.com/packs/downtowncitymegakit.html) — darmowe CC0 modele modułowe, wybrane elementy ulicy, bez płatnych plików Source.
- Sprawdzić prawa do wbudowania/redistribucji każdej obecnej postaci. Zweryfikować import w Built-in Render Pipeline; nie przełączać całej gry na URP. Modele do publicznego repo tylko z prawem redystrybucji. Nie obciążać gracza ręcznym importem w finalnym WebGL.

## Bramka jakości
- Start desktop i telefon, dwa wybory i powrót; wejście po zaproszeniu do pokoju nie zmienia zachowania.
- Wykonanie rozdziału w WebGL w dwóch pełnych przejściach: nowa gra, zapis/odświeżenie, wznowienie, zakończenie, powrót do Tajnych Akt. Zapis głównej gry bez zmian.
- Przed scaleniem do main zweryfikować, że obydwie postacie rzeczywiście są spakowane i animowane. Bez modeli, nie publikować przygody jako dostępnej.
