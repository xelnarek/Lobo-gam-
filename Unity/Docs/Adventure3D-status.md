# LOBO Adventure 3D — stan, decyzje i priorytety

## Halina • plotki na obu podwórkach
- Trzy nowe nagrania Haliny z AI Voice Generator: przed sprostowaniem i po obu decyzjach. W Bulwarze pojawia się to samo pytanie o klatkę dla gracza wracającego po tropach Ikara, bez zmiany dwóch odpowiedzi o kopercie i zebraniu. Wspólne klucze nagrań, bez zmiany postępu i systemowego TTS.
- 499 unikalnych nagrań; 496 dotychczasowych zachowanych. Następne pary rozmów po odnowieniu bezpłatnej puli.

## Centrala klatki 4 • głosy
- 12 nowych nagrań AI Voice Generator: dwa zeznania, dwie kwestie Joanny, pięć ukrytych numerów centrali, zegarynka i dwa wyniki. 496 unikalnych nagrań, istniejące 484 zachowane bajt w bajt. Najważniejsze zeznania i zegarynka w paczce, pozostałe bezpośrednio w WebGL.
- Pytania Joanny odtwarzają się przed odpowiedziami świadków. Centrala odtwarza nagranie wynikowe bez prefiksu UI, umożliwia powtórzenie po wznowieniu i nie powtarza automatycznie całej transkrypcji podczas decyzji. Bez systemowego TTS. Numer 013 spójny z osobnym schronem i podsłuchem w piwnicy.

- Na dokładnym WebGL #155 w Chromium 390 × 844 wszystkie 12 nowych nagrań odtworzyło się do końca przy 0,75×; pytania przed odpowiedziami, pięć numerów i archiwum, dwa rozstrzygnięcia i zapis. Bez systemowego TTS.

## Nocny atlas i płynność na telefonach
- Menu korzysta z grupowanych siatek osiedla i skrótów z ikonami. Ustawienia odsłaniają scenę, układ przechodzi z dolnego panelu w boczny. Mapa pokazuje model osiedla lub urzędu z kamery ortograficznej. Zachowuje cel, odległość i dostępność przejść. Rozsunięte znaczniki łączą się z rzeczywistymi punktami.
- Zmiana gęstości pikseli nie zeruje dotyku. Przy utrzymującym się spadku poniżej 20 kl./s na telefonie profil może spaść wcześniej. Zostają progi powrotu, cienie kierunkowe i kontaktowe. Odchudzono generowanie tekstur, cienie drobiazgów i latarni, odświeżanie cieni mieszkańców. Poprawiono detale balkonów, odpływy i poświatę księżyca.
- Lokalnie 882 testy C#, 126 testów Node po poprawkach i kontrola struktury. Pierwszy WebGL przeszedł test Chrome i dodatkowy przebieg dotykowy z obrotem, wskazaniem, wyczyszczeniem trasy i powrotem do ruchu. Po obejrzeniu klatek zmniejszono obszar renderowania w ustawieniach, zwolniono miejsce na dachy w atlasie i poprawiono odczyt poniżej 1 kl./s. Ponowny test w CI. Do pomiaru na sprzęcie gracza pozostaje wpływ na FPS. Bez zmian zapisu, filmu nowej gry i głosów.

## Piotr ma drugą • centrala klatki 4
- Odwrócenie listy w torbie odsłania dopisek Piotra i ślad Kluski. Druk korzysta z wolnego miejsca w arkuszu 2048 × 1024, bez nowej tekstury, dodatkowej kamery czy trójkątów.
- Bułeczka i Wiesiek podają fragmenty numeru w dowolnej kolejności. Domofon pozwala sprawdzić archiwum, znaleźć pięć żartów i zdecydować, kto pozna treść rozmowy. Zachowany dostęp do pięciu mieszkań. Stan zapamiętują trzy nowe pola w zapisie v1.
- Mapa, dziennik, rozmowa mieszkańców, wyjaśnienie Piotra i dopisek w każdym z trzech finałów uwzględniają wynik. Sprostowanie nie zastępuje pięciu obowiązkowych dowodów. Bez zmian plików mowy i filmu nowej gry.
- 872 kontrole C#, w tym obie kolejności, próba zgadnięcia, wznowienie i dwa warianty, oraz kontrola struktury i UV przeszły przed kompilacją. Po połączeniu z aktualizacją mieszkańców przeszło 877 kontroli. WebGL w Chromium 390 × 844 potwierdził dotykowe odwrócenie listy, czytelność pisma i pierwszy wpis w torbie. Latarnia zasłaniała stary domofon przed skrzynkami. Klawiaturę przeniesiono na lewą stronę drzwi. Ponowny test dotyku wymaga kompilacji tej poprawki.

## Przedmioty • oględziny 3D
- 16 autorskich siatek w Evidence.glb i jeden arkusz Evidence.png 2048 × 1024 z mipmapami. Lista i ogłoszenia mają indywidualny druk, zagięcia i spinacze. Nowe są też szalik, torba piekarni, paragon, moneta, stempel, kaseta, bezpiecznik i trzy puszki. Bez zmian identyfikatorów, zapisów ani kształtów kolizji.
- Torba pokazuje zebrane znaleziska w obracanym podglądzie. Kamera renderuje tylko przy zmianie kadru. Bufor 768 px na kompaktowych urządzeniach lub 1024 px na dużym ekranie jest zwalniany po zamknięciu.
- Źródła własne w Unity/Tools/Art. Generowanie z głównego katalogu przez node Unity/Tools/Art/evidence_atlas.mjs (Inkscape) oraz blender -b -t 2 -P Unity/Tools/Art/evidence.py. Weryfikacja przez python Unity/Tools/Art/verify_evidence.py. Łącznie 19 380 trójkątów, jedna sekcja materiału na przedmiot.
- Przed budową przeszło 829 kontroli C#, 114 testów głosów i hostingu oraz walidacja struktury i UV. Do sprawdzenia w gotowym WebGL pozostają wydruk, obrót i zamknięcie podglądu.

## Ikara 15 • Krypta 13
- Sekret 28 w piwnicy. Na regale stoją trzy puszki. Pierwsze stuknięcie zapisuje podpowiedź w dzienniku. Trzecia puszka po pierwszej uruchamia scenę w rozdzielni. Środkowa resetuje sekwencję bez zmiany zaworów Marka. Film można pominąć i powtarzać przy trzeciej puszce. Mandat Kluski zapisuje się raz.
- Oryginalna satyra z mieszkańcami schronu i Mistrzem Rozliczeń. Osobna dekoracja z rozsuwanymi drzwiami i mechanicznym licznikiem powstaje dopiero po odkryciu. Siedem dodatkowych nagrań AI Voice Generator.
- Weryfikacja logiki obejmuje 829 kontroli C#, w tym wznowienie zagadki. Na ranczu w WebGL potwierdzono poprawiony kadr Asi oraz dotykowe przełączanie pras i zapis kwitu po pominięciu filmu z prezeską.
- W teście WebGL 390 × 844 wybrano puszki 1 i 3, odtworzono siedem nagrań do końca, pominięto powtórkę i odczytano zapis. Stan zaworów Marka pozostał 1/3. Po teście usunięto uliczne akcesoria zasłaniające twarz Jadzi i zmniejszono prześwietlenie.

## Ranczo Rafała • głosy w terenie
- Dziesięć osobnych nagrań AI Voice Generator: cztery obserwacje Joanny, cztery żarty po werdykcie oraz dwie reakcje Rafała. Odtwarzają się tylko po interakcji. Oba filmy i dotychczasowe nagrania pozostają bez zmian. Brak nagrania nie uruchamia głosu systemowego.

## Ranczo Rafała • Lista płac
- Przy królikach polecenie WĘSZ wysyła Kluskę do nory. ODBIERZ wymaga obecności psa. Ten sam trop można wybrać w torbie. Wybiegi mają ślady, oświetlenie i reakcje zwierząt. Stare zebrane tropy pozostają ważne.
- Po wyborze gospodarza można otworzyć kasę trzema prasami w stajni. Kolejność zależy od werdyktu. Pomyłka kasuje wyłącznie formularz, postęp zapisuje się po każdej prasie. Kwit 217 trafia do torby i dziennika. Film „Lista płac” ma dwa otwarcia, sześć nagrań, pomijanie i powtórkę przy prasie. Bez zmian w intro i wcześniejszych nagraniach.
- Przed budową przeszło 825 kontroli C#, 112 testów hostingu i głosów oraz kontrola struktury. W WebGL na emulowanym ekranie 390 × 844 potwierdzono trop, odbiór pieczęci, zapis kwitu i pięć pełnych nagrań po przywróceniu Rafała. Po obejrzeniu ujęć przesunięto kamerę poza prasę i zmieniono napisy zagród. Pozostaje sprawdzenie nowych kadrów i wyboru prezeski.

## Butelkomat • Skarb państwa
- Pierwsze sprawdzenie automatu po przyjęciu zlecenia uruchamia kradzież. Kaucjusz to autorski robot z chwytakiem, ruchomą głową i optyką. Scena ma pięć nowych polskich nagrań, napisy, pomijanie i powtórkę z torby. Pozostałe głosy i intro bez zmian.
- Po odzyskaniu kodu z Kluską trzeba odnaleźć robota przy skrzynkach i rozliczyć różnicę między kaucją a opłatą. Podpis decyduje, kto zapłaci. Aktywny zwrot sprzed aktualizacji nie wymaga powtarzania oględzin. Powtórki filmu nie zmieniają stanu.
- Przed budową przeszło 798 kontroli C#, kontrola struktury i testy danych głosowych. Pozostaje sprawdzenie projekcji WebGL i sterowania na telefonie.

## Kino pod blokiem • dwie kopie z 7C
- Rozmowa lub sprawdzenie urządzenia uruchamia prowadzenie w atlasie przed podniesieniem VHS. Po trzech rekwizytach wybór kopii u Poli albo Felka jest opcjonalny. Projektor przełącza montaż po projekcji lub pominięciu.
- Mechanika 3D aparatu, snop światła, warstwy animacji wycinankowej, kontroler i wezwanie 217. Powtórki dają osobne wpisy w dzienniku i tylko jedno odkrycie za kino. Dawne zapisy zachowują zaliczenie. Bez nowych plików filmowych, zmian w nagraniach i intro.
- Przed budową przeszły 792 testy C#, 136 Node i kontrola struktury. Do weryfikacji na urządzeniu pozostaje czytelność projekcji w pionie.

## Sterowanie w terenie • Kluska, kamera i stacja
- Węszenie przy obiekcie działa po zatrzymaniu, bez wymuszania bezruchu w środku kroku. Sprawdzanie widoczności ignoruje Asię i psa, zachowuje przeszkody i różnicę wysokości. Na tropie Ikara można podać kopertę po zebraniu ogłoszenia i zeznania. Skrót szanuje aktywne komendy.
- Kamera natychmiast ustępuje ścianom, ale odczekuje 90 ms przed wysunięciem po nagłym zbliżeniu. Zmiana lokacji zeruje korektę. Etykiety reagują na stan torby, radia i kursu 000. Skrzynka po włączeniu potwierdza zasilanie.
- Przed budową WebGL przeszło 786 testów C#, 135 Node i kontrola struktury. Pozostaje ocena płynności na fizycznym telefonie.

## Linia 000 • Kurs widmo
- Jedno zbadanie rozkładu zapisuje odkrycie i aktywny pomiar Zdzisława. Pomiar sprzed aktualizacji lub wcześniejsza wizyta pozwala dokończyć sprawę bez ponownego badania wiaty. Pozostałe bity odkryć i główne radio pozostają niezależne.
- Przystanek i zapis sygnału w torbie otwierają strojenie. Po trzech impulsach na 98,4 MHz można wezwać autobus. Kluska reaguje na sygnał. Tryb ograniczonego ruchu wyłącza efekt zakłóceń i oczekiwanie na impulsy.
- Film Unity odtwarza kurs z 1985 r. na odizolowanej ulicy z ruchomymi drzwiami i biletem. Nagroda zapisuje się przy odbiorze sygnału, również przy pominięciu filmu. Torba pozwala odwrócić bilet, przeczytać historię wiaty i powtórzyć kurs. Zdzisław rozpoznaje kasownik.
- Kontrole wstępne obejmują 771 testów C#, 135 testów Node oraz strukturę projektu. Pozostaje weryfikacja WebGL na sprzęcie mobilnym. Bez wymiany głosów, filmu nowej gry ani dodatkowych paczek.

## Przygoda 3D • Ruch i renderowanie osiedla
- Roślinność, słupki i girlandy korzystają z sektorów 22 m. Zmiana jakości i odległość sterują geometrią z marginesem 4 m. W czasie ruchu powstają najwyżej dwie partie na klatkę. Kolizje, cele, trasy i obiekty interakcji pozostają w świecie. LOD obejmuje też sylwetki mieszkańców i dekoracje parku.
- Ruch w grze uwzględnia drogę po kolizjach, fazę kroków podczas zmiany tempa i krótszy krok przed skrętem. Asia ma ograniczoną korektę podparcia stopy. Kamera oblicza kadr niezależnie od poprzedniego skrócenia przy ścianie. Tablice przeniesiono poza oś alei.
- Kontrole przed kompilacją obejmują 760 zaliczonych testów C#, 123 testy Node oraz strukturę Unity. Bazą jest a144124, park (0,6 m, −75,5 m), obrót 180°, emulacja Androida 390 × 844 na SwiftShader. Na postoju zmierzono 539 wywołań rysowania i 291 595 trójkątów na klatkę. To test obciążenia renderera, nie pomiar sprzętu gracza. Kompilacja Unity i testy Chrome przeszły. Na tej samej trasie wersja 2965658 na postoju wymagała 485 wywołań i 271 370 trójkątów na klatkę. Przy renderowaniu programowym FPS spadły z 1,28 do 0,75. W ruchu też odnotowano spadek FPS, więc pomiar nie potwierdza lepszej płynności. Pozostają testy na fizycznym telefonie i GPU komputera.
- Bez zmian w danych zapisu, głosach i filmie nowej gry.

## Nagrania • Masa spadkowa
- 13 nowych nagrań AI Voice Generator: Roman „Wizjer” (7, Crisp) i Lutek „Lewarek” (6, Deep), 396 łącznie. Wszystkie istniejące nagrania i oba filmy zachowane. Klucze tekstowe odpowiadają dokładnie dialogom, a w nagraniach pominięto same etykiety mówców. Nie nagrywano komunikatów interfejsu ani opisów przedmiotów.
- Trzeci niezależnie ładowany, przypięty skrótem pakiet mieści się w limicie 4 MiB. Dwa wcześniejsze pliki pozostają identyczne bajtowo; archiwum nadal mieści się w limicie 200 wpisów. Testy obejmują trzy pakiety, ich niezależne ładowanie, odrzucenie czwartego, duplikaty oraz brak głosu systemowego.
- Weryfikacja WebGL i publikacja wymagane przed uznaniem aktualizacji za publiczną.

## Park nocą • Masa spadkowa
- Od strony bloków przy wejściu do parku Lutek „Lewarek” szuka puszki kreatyny. Roman „Wizjer” przy poprzecznej alejce rozpozna oznaczenie, a alternatywnie Kluska może doprowadzić do puszki po zapachu. Właściwa ławka leży po zachodniej stronie przed wyjściem na cmentarz. Powrót do Lutka kończy zadanie na jeden z dwóch sposobów. Żart o osiedlowym wywiadzie i tabliczka na sztandze są niezależne od głównej sprawy.
- Nowe postacie są fikcyjne. Wykorzystano własne warianty strojów oraz cztery autorskie modele na wspólnej palecie IkaraYard. Bez zmian głosów i filmu nowej gry. Stan, trop Kluski i sekret zapisują się w dotychczasowym zapisie. W starszych zapisach zadanie jest dostępne od początku.
- Płynność na osiedlu. Aktualizacja oświetlenia obejmuje wybrane lampy i wygasające poprzednie światła. Test odległości tablic poprzedza odczyt transformacji. Poprawiono układ współrzędnych wiatru, ograniczono animację kaczek w oddali i uproszczono szukanie tropów.
- Przed publikacją przeszły 752 testy C#, 123 testy skryptów i sprawdzenie struktury. W WebGL na zapisach testowych sprawdzono przyjęcie, rozmowę z Romanem, odbiór puszki i pomoc seniorom. Po teście poprawiono etykiety, krzew przy ławce i punkt dojścia Kluski od strony alejki. Wcześniej pies celował w środek przeszkody.
- Pomiar z rendererem programowym wykazał, że pomijanie wszystkich klatek dłuższych niż sekunda uniemożliwiało obniżenie jakości przy trwałym przeciążeniu. Licznik zbiera teraz przynajmniej sześć próbek na okno. Dekoracje bez kolizji mają ograniczony zasięg renderowania, a niski profil ogranicza liczbę świateł liczonych na piksel. Przy wyjściu ustawienia są odtwarzane. Pozostaje pomiar na telefonie fizycznym.

## Podwórko i garaż Michała
- Oryginalny zestaw IkaraYard z Blendera obejmuje dwustronny zegar 19.10, drewniane stoliki, prowadnice i ruchome segmenty bramy, skrzynkę zamka z kontrolką oraz regały z narzędziami. W warsztacie silnik stoi obok odkurzacza. Numery wiszą przy swoich haczykach, puste miejsce to 03.
- Gołębie mają ruchome szyje i składane skrzydła. Kończą lądowanie po odejściu gracza. Skrzydła i segmenty bramy korzystają ze wspólnej palety. Zachowano identyfikatory interakcji, zapisy, głosy i film po rozpoczęciu przygody.
- Przed budową sprawdzono 11 siatek z UV, strukturę Unity, 735 testów C# i 123 testy skryptów. W pierwszym teście WebGL 390 × 844 na zapisie z trzema wskazówkami otwarto bramę dotykiem i uruchomiono zagadkę kalki. Szyld zasłaniał numery z perspektywy Joanny także po wznowieniu. Dodano oddzielny kadr na prawdziwą tablicę i obniżono kamerę w wejściu.

## Ławki i słupy na Bulwarze
- W mobilnym ujęciu przy Halinie stare siedziska po przeskalowaniu miały po 3,4 m i przecinały się. Drewniane ławki o długości 1,82 m korzystają ze wspólnych siatek listew i emaliowanego stelaża. Kolizja wynika z ich nowych wymiarów. Zmiana obejmuje osiedle, park i poczekalnię.
- Przesunięto poświatę i źródło światła do klosza nad wysięgnikiem. Ciemny metal słupa zastępuje biały odczyt pojedynczego piksela atlasu. Kolizja słupa obejmuje też wysokość kamery.
- Przeszła kontrola struktury i 61 testów hostingu. Kontrola obrazu przy Halinie w pionie i poziomie wymaga odtwarzacza WebGL.

## Krój płaszcza i linia 000
- Model Joanny ma węższą talię i biodra, dopasowany pasek, klamrę i łagodniejsze przejście od bioder do rozciętego dołu. Piotr ma poprawioną linię koszulki. Kluska ma delikatnie podwinięte uszy i brzuch. Siatki zachowują rig, UV, liczbę trójkątów i animacje. Odtworzenie zmian z oryginalnych GLB z 042687d narzędziem Unity/Tools/tailor_adventure_cast.py.
- Ruch w spoczynku nakłada się na pozycję z klipu. Nowa torba ma ruchomy zaczep, klapę i zapięcie. Latarka ma profilowaną obudowę. Medalik Kluski reaguje na przyspieszenie.
- Wiata ma mokre szyby, ławkę z listew, rozkład i wyświetlacz. W wątku Zdzisława po sprawdzeniu rozkładu numer linii na sześć sekund przechodzi w 98,4. Zmieniono faktury drewna, betonu, metalu i tkanin. Mapy normalnych wykorzystują trzy wiersze próbek.
- Porównanie w Blenderze wykazało rozsunięte krawędzie na ubraniu. Wyrównano bliskie pary krawędzi, zachowując położenie stóp, twarzy i dłoni. Kontrola odrzuca odwrócone lub zapadające się trójkąty.
- W WebGL na wersji testowej sprawdzono przejście od chodu do biegu oraz wskazówkę 98,4 po użyciu rozkładu w emulacji Androida. Przed budową przeszło 735 testów C#, 123 testy JS, kontrola struktury Unity oraz integralności płaszcza. Pozostaje ocena na fizycznym telefonie i pomiar płynności.

## Detale Bulwaru i piwnica Marka
- Osiedle ma kierunkowe światła latarń, korektę skali tekstur na dużych ścianach i cienie kontaktowe dopasowane do nachylenia podłoża. Pomiędzy istniejącymi pomiarami gruntu cień śledzi ruch stóp i łap.
- Pod sklepem pojawił się druciany wózek na kółkach i cztery donice z pelargoniami. Siatki zgrupowano według materiału, pozostawiając poprzednie bryły kolizji.
- Ikara 15 ma warsztat z narzędziami, regał weków, rzeźbiony kamień i relikt. Manometr pokazuje stan już zapisanych zaworów. Błędny ruch ponownie podnosi ciśnienie. Nie zmieniono formatu zapisu.
- Do weryfikacji wizualnej na telefonie pozostają schody, nocne światło przy sklepie i czytelność wskazówki po wznowieniu. Testy C# obejmują cały cykl ciśnienia.

## Sprawy w toku
- Torba → Tropy lub Postęp → Sprawy w toku. Skrót J na PC otwiera tę samą listę. Dostępnych jest 19 wątków, w tym kino i sabat. Lista wyświetla tylko rozpoczęte i niezakończone sprawy.
- Wskazanie śledzi okolicę następnego działania na podstawie aktualnych dowodów. Zmienia rejon po postępie, znika po zamknięciu sprawy, nie prowadzi do ukrytych przedmiotów. Używa istniejącego pola atlasGuide. Zwykłe pinezki i cel główny pozostają dostępne. Bez zmian głosów ani filmów.
- W teście 390 × 844 na pierwszej paczce #128 udało się przełączyć trzy cele na stole Marka, wybrać dotykiem sprawę Haliny i zachować wybór po wznowieniu. Poprawiono rozbieżność wskazania z głównym celem HUD i ukryto domyślne paski przewijania na dotyku.
- 730 lokalnych testów C#, 116 testów JS i kontrola struktury zaliczone. Test WebGL rozszerzony o otwarcie i zamknięcie listy z aktywnym wskazaniem. Do sprawdzenia na urządzeniu pozostaje dotyk i czytelność listy przy wielu sprawach.

## Interakcje w tłumie i przy warsztacie
- Gdy dostępnych jest kilka celów, Zmień na dotyku lub Q na klawiaturze przełącza między nimi w stałej kolejności. Zasięg i przeszkody nadal obowiązują. Drobne zmiany kąta nie przełączają automatycznie celu. Podpisy akcji reagują na zmianę stanu bez odchodzenia od obiektu.
- Zaznaczenie przylega do powierzchni przedmiotu. Marek szuka przy brzegu stołu, zostawiając widok na kamień i relikt. Lokalnie 716 testów C#, 91 JS i kontrola struktury zaliczone. Osobno sprawdzić w grze na telefonie wybór dwóch sąsiednich obiektów.
- Cloudflare czeka na zweryfikowaną paczkę tego samego SHA do 22 minut. Poprzedni limit 12 minut nie wystarczył dla #122.

## Kluska — komendy w terenie i waga w 7C
- Skrót K lub Torba → Kluska. Można wskazać konkretny odblokowany zapach, w tym zgubę Tomasza i torbę Piotra. Komendy nie przerywają noszenia klucza. Przywołanie anuluje tropienie.
- Na wadze w 7C Kluska przechodzi do pozycji Zostań po faktycznym dojściu. Lampka i wskazówka reagują na nacisk. Nadal wymagane są dowody i osobna interakcja przy zamku. Stare zapisy nie wymagają migracji.
- 706 lokalnych testów C#, 91 JS i kontrola struktury zaliczone. Test Chrome rozszerzony o otwarcie komend skrótem. Do oceny w grze na telefonie pozostają czytelność wskaźnika i dojście psa do wagi przy zablokowanym środku.

## Tropienie i atlas
- Kluska korzysta z lokalnych współrzędnych schodów Ikara 15 i z przejść między rejonami. Ostatnie dziesięć odcisków łap podczas tropienia rysuje jedna siatka bez kolizji. Przełącznik podpowiedzi wyłącza też odciski.
- Zapis Adventure przechowuje wybór miejsca albo tryb prowadzenia do okolicy celu. Stare zapisy bez wyboru pozostają zgodne. Wejście do urzędu czyści wskazanie. Legenda liczy aktualne miejsca.
- Lokalnie 695 testów C#, 91 testów JS i kontrola struktury zaliczone. Test przeglądarkowy dodatkowo sprawdza wskazanie po wznowieniu. Do oceny na telefonie pozostają czytelność łap i przejście schodów w obie strony.

## Stan bieżący — 27.12.2026
- Ostatnia potwierdzona produkcja: #114, commit `f277f21536658ac967f10429e6e38f9c3813f721`. Main i manifest Cloudflare zgodne, cztery workflow zaliczone, 187 plików publicznych oraz ZIP sprawdzone niezależnie. [Adventure 3D](https://lobo-preview.xelnarek.workers.dev/unity/index.html?mode=adventure).
- W #114 poprawiono przenikanie dłoni Bombla przy biodrach, materiały mieszkańców, tatuaż i flagę Rafała oraz gęstość tekstur chodnika. Sprawdzone rzeczywiste sceny filmowe, trop szalika Kluski i blokada donicy; pozostają miejscowe niedoskonałości geometrii oraz pomiar na fizycznym telefonie.
- Kandydat #115: rozmówcy nie przerywają nagrania poprzednika; start wymaga nagrań obu ról (lub jawnego trybu napisów); sprawdzanie prześwitu respektuje pozycję głowy i ściany, rekwizyt zwalniany przed odpowiedzią. Wspólny zegar dziewięciu przerywników zatrzymuje cięcie kadru, gdy nagranie jeszcze się ładuje lub odtwarza; pominięcie i ograniczony czas oczekiwania pozostają czynne. Testy źródłowe i bridge zaliczone; końcowa kompilacja i rzeczywista rozgrywka wymagane przed publikacją.
- Na dokładnej publicznej wersji #114 kontrolowany test WebGL z opóźnieniem startu plików audio o 1,8 s odtworzył ucięcie 5/6 kwestii Bombla. Test regresji zachowany w `scripts/smoke-adventure-films.mjs`; musi przejść na aktualnym kandydacie. Test wolnej mowy .75x sprawdza realną kolejność zakończenia i rozpoczęcia dwóch wypowiedzi.
- Nowe oryginalne modele uliczne (samochód, dostawczak, rower, kontener) zachowują poprzednie koperty kolizji. Blok/kiosk uzyskały UV i mikrotekstury w skali metrycznej, ławka/paleta/kosz skorygowane parametry materiałów. Dopasowanie stroju Rafała zmniejszyło pary przecięć skóry z koszulą w próbkach Blender 4.3.2: idle 25→15, interact 51→13, walk 224→108, wave 58→48; to nie pomiar FPS ani kompletna eliminacja clippingu.
- Film menu: remaster istniejących dziewięciu ujęć, 720p 20→30 fps, 34,4 s, lektor −25→−19 LUFS i kadrowanie telefoniczne. Oryginalny film Nowa gra jest bajtowo niezmieniony (SHA-256 9736b60e03ee9cc6f736495f5cc2882d3c0e9e38aa1f089af5260349ad6b31fa).
- 22 faktycznie pobrane segmenty AI Voice Generator tworzą 7 nowych kluczy (Marek, dwie pełne wymiany NPC) i 13 wymian starszych Piper. Razem 308 kluczy: 288 starych audio bajtowo identycznych, 13 podmienionych, 7 dodanych. Nie zastępuj głosów systemową syntezą. Pozostało 10 starszych Piper, provider zgłosił limit 25 zleceń/3h i błędy generacji; nie kupowano kredytów.
- Lokalnie 80 testów Node, struktura i weryfikacja geometrii zaliczone. Przed produkcją konieczna końcowa kompilacja Unity oraz test rzeczywistej wersji WebGL.
- Poniższe wpisy są historią, nie najnowszym statusem wydania.


## Ranczo Rafała — Pieczęć narodu

- Wschodnie wyjście z parku na końcu poprzecznej alejki. Cztery wybiegi, otwarta stajnia, po dwa zwierzęta każdego gatunku. Gospodarz uruchamia pomijalną scenę i zadanie nr 17.
- Cztery poszlaki, udział Kluski przy norze, dwa rozstrzygnięcia i zapis w dzienniku. Osobne granice zapisu po wschodniej stronie parku.
- 618 kontroli C#, 58 testów Node, struktura i import 5 GLB w Blenderze. Do sprawdzenia w grze kadry sceny, dojście psa do nor i wznowienie za bramą.

## Kamera i sekrety uliczne

- Kamera liczy prześwit od Asi, natychmiast skraca dystans przed ścianą i łagodnie wraca. Ciągłe pole widzenia, węższy kadr rozmowy i układ na telefon.
- Cztery sekrety w dzienniku, reakcje na Ostatni kurs i nowe wymiany zdań po drodze. Zachowana pierwsza interakcja z anomaliami Zdzisława.
- Naprawiono CS0165 przy tworzeniu przycisków dialogu. 610 kontroli logiki, pomiar na urządzeniu pozostaje do wykonania.

## Ostatni kurs i rozmowy

- Ada, Mirek i Irena prowadzą śledztwo w parku. Postęp jest zapisywany jako tramBellStage, domyślnie 0. To szesnaste zadanie poboczne.
- Wybór odpowiedzi można cofnąć przed zatwierdzeniem. Dopiero zatwierdzenie wywołuje skutki. Test przeglądarkowy sprawdza anulowanie i zapis tropu Haliny.
- Siedem zestawów dodatków na istniejących szkieletach. Profile tempa i barwy polskiej syntezy zależą od głosów urządzenia. Pierwszeństwo mają nagrania.

## Dziennik i rozmowy

- Wspólne liczniki menu i torby dla wszystkich 15 zadań oraz sekretów. Zakładka Postęp pokazuje ukończone wątki bez zdradzania pozostałych.
- Szerokość panelu dopasowana po obrocie ekranu, osobne zaznaczenie Postępu, stały przycisk powrotu w rozmowie. Testy obejmują oba wybory reliktu oraz maksymalne liczniki.

## Płynność na osiedlu

- Widoczni i bliscy przechodnie zachowują pełny rytm ruchu. Poza kadrem od 20 i 40 m rozkładamy testy kolizji na 2 i 4 klatki z limitem kroku 100 ms.
- Szyldy w czterech grupach, obie strony razem. Podpowiedź co 45 ms, ponowna kontrola przy akcji. Pomijamy identyczne zapisy. Profil 30 FPS na PC uwzględnia limit klatek.
- Lokalnie 595 kontroli C# i 57 testów hostingu i głosu. Pozostaje pomiar czasu klatek w WebGL na urządzeniu.

Aktualizacja: 25.12.2026, 16:53 CET.

## Wieczór na Ikarze — ruch i światło

- Ruch głowy, kierunek spojrzenia, przechył przy skręcie, wygaszanie gestów mowy. Sześć zdublowanych świateł zastąpionych jedną pulą z łagodną zmianą natężenia. Zachowane niezależne sterowanie światłem sabatu.
- Fałdowane tkaniny i wirniki reagujące na odległość, maska zanikania pyłu i świetlików, zacieki przy łączeniach płyt, przetłoczenia metalu i poprawa mapowania kałuż. Bez nowych plików danych i pobrań. Zmniejszona liczba cząstek na małych ekranach.
- Test struktury i 46 kontroli Node zaliczone. Potrzebny pomiar na fizycznym telefonie i ocena kadru w ruchu. Bez deklaracji FPS.

## Wersja publiczna (potwierdzona)
- Commit `e6608740fa530094256961cd8e349c6e00ccb76b`, Cloudflare: [Przygoda 3D](https://lobo-preview.xelnarek.workers.dev/unity/index.html?mode=adventure).
- Main WebGL, core i quality zakończyły się poprawnie. Worker wdrożył pliki, ale natychmiastowa kontrola loadera zwróciła 409 w trakcie propagacji. Publiczny manifest, cztery przypięte URL, wszystkie siedem sum SHA-256, health API, katalog 37 spraw, ZIP CRC i siedem hashy niezależnie potwierdzone; stary pin zwraca oczekiwane 409.
- Rzeczywista rozgrywka PR61 na emulowanym Androidzie 390×844: izolowany test wznowienia starego zapisu ukończonej stacji, trzy poszlaki, rozmowa, terminal, przejście przez bramkę, Piotr i finał „Czas dla wszystkich”. Nie jest to pełne przejście od prologu ani test na fizycznym telefonie.
- [ZIP](https://github.com/xelnarek/Lobo-gam-/releases/download/unity-webgl-e6608740fa530094256961cd8e349c6e00ccb76b/LOBO-Unity-WebGL.zip), SHA-256 `c7f61939ca5a60a2ff60c209022c54cb3eabe7d597b40dace47e14cfe9452834`.
- Publiczne: odrębna przygoda 3D z osiedlem, garażem, stacją, finałem Urzędu Rzeczy Zaginionych, dwoma zakończeniami, torbą, pokojową drogą na stacji, czterema profilami jakości i mobilnym sterowaniem. Grafikę lokacji i płynność nadal rozwijamy.

## Etap 1 — żyjące osiedle (weryfikacja)
- Kod i trzy zoptymalizowane, riggowane modele CC0 (Bombel, Sąsiad, Michał), patrol, dialogi i opcjonalna zagadka garażu: commit `5d39afe07d10d37b19dbb3610faf31c334184cbe`.
- Przeszło 23 testy JS, kontrola struktury i diff. Testy domenowe dodane, rzeczywisty build i rozgrywka do sprawdzenia przed scaleniem.
- Nie zmieniać głównego śledztwa ani zapisów; dodatkowa poszlaka jest opcjonalna.
- Po potwierdzeniu Unity, CI i rzeczywistej interakcji: scalić do main, zweryfikować nowa publikację Cloudflare i podać link.

## Kolejność priorytetów
1. Dopracować czytelność celów, interakcje i animacje osiedla, w tym reakcje Kluski; zakończyć etap 1.
2. Rozbudować kampanię: garaż, sklep, Martwa Antena, Urząd Rzeczy Zaginionych i finał z Piotrem, przynajmniej dwie konsekwencje wyborów. Nie deklarować gotowych aktów, zanim są grywalne.
3. Dalsza optymalizacja na podstawie pomiarów: rozmiar, draw calls, czasy klatek, pamięć, cienie i rozdzielczość na telefonie; bez płatnych usług.

## Powtarzalna procedura publikacji
- Jedna partia zmian na raz w main; praca i testy na osobnej gałęzi, bez anulowania aktywnej kompilacji produkcyjnej.
- Zasoby CC0 z atrybucją w ASSET_CREDITS; żadnych prywatnych zdjęć w repo.
- Nie publikować wyłącznie na podstawie kompilacji; sprawdzić realny smoke desktop/Android, manifest publiczny i zgodność z commitem.
- Cloudflare Workers ma limit pojedynczego statycznego pliku; dane i WASM kompresować Brotli. Dla tej wersji data 20 401 454 B, wasm 6 482 833 B po kompresji; oba w limicie. Po pobraniu z publicznego linku hashe odkodowanych plików muszą odpowiadać manifestowi.
- Jeśli smoke przestaje przechodzić, odtwarzać na artefakcie diagnostycznym i naprawiać źródło. Nie osłabiać testu ani nie wymieniać działającego wdrożenia na niezweryfikowane.

## Korekta po testach użytkownika (15:33 CET)
- Zgłoszenie z Androida: HUD zasłaniał świat, niejasny przycisk badania zamiast rozmowy, akcje walki widoczne na osiedlu, zbyt duże etykiety, sztuczny sztywny płaszcz oraz niespójne kreskówkowe NPC.
- Priorytet: ukończyć etap 1 z poprawkami, dopiero potem rozbudowywać kolejne akty. Zmiany w jednym PR, bez zakłócania aktualnej produkcji.
- Kod: mniejszy HUD i zwijany cel, automatyczny limit skali względem CSS viewportu, wygaszane statusy, kontekstowy przycisk rozmowy/badania, walka jedynie przy zagrożeniach, rozmowa możliwa przed zebraniem listy. Modal rozmowy ze scrollowaniem i odłączonym sterowaniem świata. Etykieta tylko wybranego NPC. Szersze ujęcie w pionie, spokojniejsze światło, zmienione skalowanie tekstur.
- Modele: cztery NPC o dorosłych proporcjach z modelami CC0, rig i tekstury 512 px, lokalna optymalizacja; usunięto sztywną bryłę płaszcza z Joanny do czasu wykonania prawdziwego skinnowanego stroju. Nie jest to kompletna wymiana oprawy wszystkich lokacji.
- Weryfikacja: lokalnie 23 JS, struktura i diff; rzeczywisty WebGL, screenshoty pion/poziom, tap przedmiotu, potwierdzenie rozłożenia HUD i rozmowa z mieszkańcem sprawdzane przez rozszerzony smoke CI. Brak deklaracji działania na prywatnym telefonie do momentu testu.

### Obserwacja WebGL 29ee682 (15:48)
Kompilacja, core i quality zakończone poprawnie, realny smoke odtworzył przeszkodę: ławka ustawiona w poprzek dojścia do Haliny blokowała ruch przy X=-4,12, Z=-28,935 i zasłaniała raycast do NPC. Potwierdzono to na dokładnym diagnostycznym artefakcie i zrzucie. Przeniesiono gotową ławkę CC0 na bok chodnika, patrol sąsiada nie przecina podejścia; poprawiono szerokość rzędu akcji, przymocowane napisy i kolor tła nieba. Rozszerzony test wykonuje rzeczywistą odpowiedź Haliny również dotykiem, sprawdza flagę dowodu i zamknięcie modalu. Wymaga ponownego WebGL CI przed scaleniem, poprzedni build nie jest do publikacji.

Niezależna próba diagnostyczna 29ee682 w Chromium emulującym Android 390×844, DPR 2,5: podejście dotykiem do Haliny inną trasą (przez środek), otwarcie ROZMAWIAJ bez listy, tap faktycznej odpowiedzi, odpowiedź 19:08, przyznanie poszlaki (bit 2), zamknięcie i powrót sterowania **potwierdzone**. Nie jest to fizyczny telefon ani publiczna wersja. W trakcie rozmowy kamera nowej korekty skieruje się na wybranego rozmówcę.

## Etap 2 — finał: Urząd Rzeczy Zaginionych (osobna gałąź)
- W czasie trwającej kompilacji etapu 1 przygotowano niezależny pakiet: po ukończeniu Martwej Anteny przejście do odrębnej przestrzeni 3D, sala urzędu i poczekalnia, urzędniczka, terminal, fizyczne trzy poszlaki, tropienie Kluski, bramka i Piotr w rzeczywistej przestrzeni. Dwa końcowe wybory z odrębnymi wpisami w zapisanym dzienniku i tekstem finału.
- Wcześniejszy stan completed z v1 oznacza ukończoną stację, a nie całą kampanię; można kontynuować bez konieczności ponownego grania. Rozdział finałowy ma zapis postępu i granice pozycji oddzielone od stacji. Przy przejściu dezaktywowana jest poprzednia lokacja.
- Piotr: darmowy model CC0 Grab3D, Blender, rig, tekstura 512px, bez prywatnej fotografii. Testy domenowe sprawdzają blokady, poszlaki, błędny formularz, dwa zakończenia i migrację.
- To implementacja w kodzie; **nieopublikowana, Unity WebGL oraz rzeczywista grywalność od stacji do finału wymagają weryfikacji**. Nie scalać na aktywny build etapu 1.
- Pozostałe rozszerzenia sklepu i garażu, animacja, większa różnorodność fabuły oraz wydajność nadal w backlogu. Nie przedstawiać tego jako kompletnej całej kampanii przed testami.

## Etap 2b — warsztat i kontynuacja do urzędu
- Połączono kod 3355bac z aktualnym osiedlem. Ruchoma brama, stół i tablica sześciu kluczy, ślad dla Kluski i opcjonalna kalka mająca wpływ na epilog. Warsztat powstaje po odblokowaniu. Po przejściu do urzędu usuwane są obiekty poprzedniej lokacji.
- Profile Niskie / Średnie / Wysokie / Ultra w menu przygody. Limit na telefonie, redukcja rozdzielczości po dwóch słabych oknach pomiaru, przywrócenie preferencji poza przygodą. Built-in pozostaje ze względu na materiały Standard i WebGL.
- Lokalnie 381 kontroli C# oraz kontrola struktury. Smoke Chrome rozszerzony o ponowne otwarcie zapisu po rozmowie z Haliną. Pełne przejście kampanii, aparat fizyczny i stabilne FPS niepotwierdzone. Priorytet po wdrożeniu to test stacja → urząd i dalsza rozbudowa sklepu.

**Budżet WebGL.** Pierwszy build PR 60 przekroczył 30 MiB (31 514 482 B). Siedem rigów CC0 używa teraz wyłącznie atlasów AdventureMaterials ładowanych przez AdventureModelMotion. Usunięto niewykorzystywane tekstury z GLB. Dane siatek, UV, szkieletów i animacji sprawdzone bajt po bajcie. Build kontroluje obecność atlasów.

### Adventure 3D • Torba i nocna zmiana
- Menu z wektorową panoramą osiedla, priorytetem wznowienia oraz rozwijanym wyborem jakości. Krótsze opisy, elastyczne przyciski dotykowe i działania zależne od obiektu.
- Torba (I lub dotyk) i tropy. Lista pozwala prowadzić Kluskę po zapachu. Paragon 0000 z pieczątką Zenka oraz jedyna kalka z warsztatu umożliwiają dwa pokojowe spotkania przy stacji. Wymagane są bliskość i widoczność. Oddanie kalki zmienia epilog, także w zapisach v1. NPC reagują na odpowiedzi, powtarzane animacje korzystają z pamięci podręcznej. Blat ma teksturę desek z projektu, szafki mają metaliczne wykończenie.
- 392 kontrole C# i verify-unity-structure OK. Dodano do testu WebGL otwarcie torby po zabraniu listy. Wynik WebGL i publikacji w GitHub Actions dla danego SHA. Nadal do ręcznej weryfikacji pełna ścieżka pokojowa i FPS na fizycznym telefonie.

### Korekta kompilacji Unity 6.6
PR61: CS0619 (GetInstanceID API wycofane) i CS0136 (powtórzona nazwa zmiennej dir). Faza animacji ma teraz niezależny prosty licznik, kierunek odwrotu ma osobną nazwę. Bez zmiany logiki walki, grafiki ani budżetu; wymaga ponownego WebGL CI.

### Rzeczywisty test finału 78663e1 (16:30)
W odizolowanym lokalnym Chrome, na emulowanym Androidzie 390×844, wznowiono syntetyczny stary zapis ukończonej stacji (format odczytany z prawdziwego zapisu testowego; nie dotykano konta użytkownika). Rzeczywiste dojście, tap kwitu, rozmowa urzędniczki, odpowiedź, trop Kluski i 3/3 poszlaki potwierdzone. Test zatrzymał się na terminalu: panel cofnięty za podstawę blokował raycast. Zmieniono całą bryłę podstawy na interaktywny terminal i wysunięto dekoracyjny panel, bez zmiany zagadki. Po reintegracji przetestować przejście przez bramkę i wybór finału.

## Etap 3 — korekta wyglądu Urzędu i publikacji (w osobnej gałęzi)
- Obserwacja z realnego finału: tekst nad bramą był ogromny z bliska, poczekalnia pusta, posadzka szumiąca. Wymaga dopracowania, nie zmiany działających zagadek.
- Styl: realistyczno-stylizowany polski urząd; przetarte lastryko, ciemna petrolowa lamperia, drewniane wyposażenie, tabliczki emaliowane, mosiądz i ciepłe/zimne światło fluorescencyjne. Zgodne z noir i istniejącą paletą Built-in. Bez zmiany render pipeline, prywatnych zdjęć ani nowych paczek.
- Kod: tabliczki odsunięte z osi przejścia, mniejszy napis terminala, lamperia i listwy, oprawy, obramowanie bramki, lastryko z trilinear/mipmaps, trzy już zaimportowane skanowane modele CC0 (krzesło, CRT, archiwum) z istniejącymi teksturami. Elementy ozdobne poza trasą, bez dodatkowych colliderów; stan zagadki bez zmian.
- Cloudflare: cały zestaw warunków manifest/index/loader/cache/409 w jednym ograniczonym polling retry. Nie osłabiono żadnej asercji. Przejściowy 409 loadera nie wymusza natychmiastowego powtórnego deployu.
- Do potwierdzenia na realnym WebGL: znana trasa urzędu, wszystkie interakcje, czytelność tabliczek, wydajność i budżet pliku. Zmiany nie są jeszcze publiczne.

### Adventure 3D – poprawki ekranu
- Usunięto walkę i przyciski ataku z aktywnej przygody. Zapis pozostaje zgodny, stacja nie wymaga pokonania Cieni.
- Poprawiono kierunek napisów sklepu, usunięto zawieszony napis, dodano ogłoszenia na tablicy i zwiększono przycisk powrotu.
- Kontrole C# i struktury wykonane lokalnie. Animowane tło menu, pełna rozbudowa świata oraz pomiar FPS wymagają dalszych prac.

### Eksploracja osiedla
- Pięć niezależnych satyrycznych notatek do odnalezienia. Zapisują się osobno w dzienniku i nie rozwiązują zagadki. Kontrole C# i struktury przeszły.

### Tomasz C.
- Sąsiad biega po wyznaczonej trasie z rekwizytem gazowym. Spotkanie uruchamia poboczne zadanie z gwizdkiem, który musi wywęszyć Kluska. Stan zadania jest zapisywany. Build i testy przeglądarkowe są wymagane.

### Bulwar Ikara – drugie podwórze
- Przejście za klatką prowadzi do nowego podwórza 38 × 34 m z blokami, oświetleniem, ławkami i ogłoszeniem. Pozycja gracza zapisuje się także poza pierwszym podwórzem. Testy builda i przejścia wymagane.
### Zabezpieczenie startu sceny i ruchu na wolnych urządzeniach
- Main 1cee393 skompilował WebGL, ale rzeczywisty CI po intro pokazał samotną Joannę na jednolitym tle; focus listy nie nastąpił. Ten sam diagnostyczny build lokalnie i z CPU throttling 6× działał, więc błąd jest nieregularny. Widoczne ryzyko w kodzie to niezsynchronizowane transformy colliderów nowej sceny i nieograniczona unscaledDeltaTime w ruchu.
- Jednorazowe Physics.SyncTransforms + osadzenie kontrolera na podłożu po konstrukcji i przejściu do urzędu, ograniczenie kroku ruchu do 100 ms oraz powrót pod powierzchnią do ostatniej bezpiecznej pozycji, bez resetu logiki lub zapisów. Test CI sprawdza realną wysokość kontrolera po intro i zachowuje wszystkie dotychczasowe asercje interakcji. Do potwierdzenia na nowym buildzie WebGL, nie uznajemy problemu za rozwiązany przed testem.

### Korekta dostępności osiedlowych znajdziek i granic zapisu
W realnym artefakcie PR64 na Androidzie emulowanym dotykiem zebrano Pralnię, Plac zabaw i Kiosk; notatka w ławce (x=-6,3, y=0,6, z=-28,3) była wewnątrz fizycznego BoxCollider, a okolica garażu kierowała focus na Michała. Oba przedmioty przesunięto na odkrytą nawierzchnię, gwizdek Kluski umieszczono poza ławką. Bez osłabiania raycastów. Rozszerzony limit X zapisu dotyczy tylko nowego podwórza; zapis podczas spadania używa bezpiecznego punktu. Weryfikacja rzeczywistego przejścia i wszystkich nowych znajdziek po WebGL.

### Menu przygody
- W menu odsłonięto scenę 3D biura Unity z ruchem kamery i działającym oświetleniem. Zgrupowano ustawienia grafiki, efektów i trybu napisów. Test WebGL i układu jest wymagany.

### Torba i tropy
- Uporządkowano listę przedmiotów w czytelne karty, wyróżniono wybraną zakładkę i zawężono panel w poziomie. Usunięto wskazówki o walce z opisów dowodów.

## Bulwar Ikara — ożywienie i dochodzenie poboczne
- Drugi dziedziniec otrzymuje mieszkańców z istniejących rigowanych zasobów CC0: patrol sąsiada i konserwatora, Bombla, Halinę, punkt odbioru oraz Michała od ławki. Postacie są rozstawione na obrzeżach placu i nie blokują głównego przejścia.
- Nowa opcjonalna sprawa 7B: zaginiona koperta uchwały. Kolejność działań: ogłoszenie na tablicy, zeznanie sąsiada, uruchomienie tropienia Kluski z torby, odnalezienie koperty i wyjaśnienie Michała. Na końcu gracz sam łączy dowody na tablicy; błędny wniosek jest odnotowany, ale nie blokuje kampanii.
- Nowe pola zapisu są addytywne w schemacie v1 (ikarClues, ikarSolved, ikarMistakes, trackingIkar); stare zapisy nadal deserializują brakujące pola jako wartości domyślne.

## Menu i kamera Adventure
- Wstępny wybór przygody otrzymuje własne otoczenie 3D Unity: fasadę wielkiej płyty, wejście, domofon, skrzynki, gablotę, kiosk, ławkę, latarnię i mieszkańców; warstwa UI Toolkit stanowi responsywny panel 2D w satyrycznym stylu osiedlowej administracji.
- Opcje obejmują profil grafiki, lektora, napisy, głośność narracji i efektów, czułość i odległość kamery, płynność prowadzenia, odwrócenie osi Y, ograniczenie ruchu oraz zasięg podpowiedzi Kluski. Ustawienia są zapisywane lokalnie i nie modyfikują zapisów śledztwa.
- Kamera TPP jest odłączona od natychmiastowego obrotu postaci: osobny rig płynnie podąża i obraca się za Asią, a kamera wygładza zmianę odległości, zachowując SphereCast przeciwko ścianom. Pełny WebGL build i test interakcji na urządzeniu pozostają wymagane przed publikacją.

### Jedno polecenie tropienia Kluski
- W rzeczywistym WebGL PR69, na odizolowanym zapisie testowym z dostępnymi dwoma tropami, dotknięcie polecenia koperty pozostawiało oba przyciski odwołania aktywne. Odwołanie koperty wyświetlało powrót psa, lecz po normalnym wyjściu zapis nadal zawierał trackingList=true. Ostatnie polecenie ma teraz wyłącznie jeden trop; odwołanie wyłącza oba. Dodano testy przełączania w obie strony i odwołania. Weryfikacja nowego artefaktu WebGL jest wymagana.


## Etap 5 — przebudowa oprawy, kamera, życie osiedla i Tomasz C. (gałąź feat/3d-menu-social-camera-tomasz-pistol)
- Menu otrzymuje teksturowane powierzchnie asfaltu, płyt, tynku, emalii, papieru, drewna i metalu; dodatkowe elementy sceny 3D, protagonistów, samochód, stojaki, donice i satyryczne tablice. Warstwa UI Toolkit dostaje wypukłe przyciski i metalowo-emaliowane panele, również podczas rozgrywki.
- Kamera przygody jest aktualizowana po ruchu w LateUpdate, ma spokojniejsze podążanie, znacznie słabsze kołysanie i wygładzanie powrotu po ominięciu przeszkody.
- Tomasz C. dostaje czarny długi płaszcz i długie włosy. Opcjonalny wątek został poprawiony z gwizdka na zgubiony pistolet; obiekt, trop Kluski, dialog, dziennik i zapis używają jednej wersji.
- Park otrzymuje dodatkowych mieszkańców tła i zestaw dekoracji rozmieszczonych po dziedzińcach. System społeczny dodaje krótkie kwestie Asi, wymiany zdań mieszkańców i sporadyczne, przestrzenne szczeknięcia Kluski.
- Testy regresji sprawdzają stan wątku Tomasza i zapis/odczyt. Wymagane są Unity Core, Quality, rzeczywisty WebGL i przeglądarkowy test kamery/HUD/animacji; do tego czasu zmiany pozostają nieopublikowane.

## Etap 4 — park osiedlowy i rozszerzenie mapy (PR #70, wspólna gałąź)
- Bulwar Ikara przechodzi płynnie w nowy, eksplorowalny park osiedlowy. Poprzednią ścianę końcową przesunięto na skraj nowej strefy; podłoże nakłada się na poprzedni dziedziniec, a granice mają fizyczne kolizje. Limit pozycji i zapis v1 rozszerzono do nowego obszaru.
- Nowy set: aleja z płyt, poprzeczny trakt, trawniki, drzewa i krzewy, latarnie, ławki, kiosk, staw, fontanna, piaskownica i plac zabaw ze zjeżdżalnią, sprężynowcem oraz matą bezpieczeństwa.
- Proceduralne tekstury: zużyte płyty chodnikowe i guma placu zabaw. Modele środowiska są lokalną geometrią Unity i używanymi już zasobami CC0; bez nowych zależności runtime.
- Mały pasażer zjeżdżalni okazuje się goblinem. Dodatkowy łańcuch: rozmowa, zbadanie trójpalczastych śladów i poprawna dedukcja; pomyłki są liczone.
- Lis patroluje park, reaguje na podejście i można go złapać. Pierwsze złapanie przyznaje dokładnie jeden z pięciu przedmiotów: monetę 2 zł, baterię, klucz do piwnicy, kulkę z automatu lub przysmak dla Kluski. Wynik zapisuje się i nie można go farmić po ponownym wejściu.
- Ukryty krasnal Biletus i fontanna z numerem zgłoszenia dodają wrocławskie easter eggi. Dialogi są wielokrotnego użytku, a odkrycia trafiają do dziennika.
- Testy domenowe sprawdzają blokady goblina, błędne i poprawne rozpoznanie, wszystkie pięć nagród, jednorazowość, easter eggi i zapis/odczyt. Wymagany rzeczywisty build WebGL oraz test przeglądarkowy mapy i interakcji przed scaleniem lub publikacją.


### Komisja Bułkowa — dodatkowy trop Piotra (gałąź rozwojowa)
- Opcjonalny łańcuch: porozmawiaj ze sprzedawczynią o reklamacji, podejdź z Kluską do fizycznej torby przed kioskiem, zbadaj kwit R-60 / 217, zapytaj Wieśka. Błędne rozpoznanie ceny bułki można poprawić. Dowód potwierdza wątek Urzędu Rzeczy Zaginionych bez blokowania głównych zagadek.
- Torba z uchwytem, zagięciem i czytelnym geometrycznym kwitem; dekoracje nie blokują chodnika. Krótki przerywnik w silniku: reakcja Asi i Kluski, bliższy kadr z istniejącej kamery (wyłączony przy ograniczeniu ruchu) i dialog możliwy do pominięcia. Zapis addytywny w v1.
- Trzy oryginalne kwestie wygenerowane w AI Voice Generator, lokalne monofoniczne Ogg Vorbis 24 kHz; przygotowane dokładne transkrypcje, istniejący lektor i ustawienia napisów, bez połączenia z generatorem w grze. Nagrania: Asia (clear), sprzedawczyni (fancy), Wiesiek (deep). To głosy syntetyczne, nie imitacje konkretnych osób.
- Testy domenowe dodane. Do potwierdzenia: Unity Core, kompilacja WebGL, dźwięk i interakcje w fizycznej scenie na telefonie, budżet danych i brak regresji. Przed tym nie scalać, nie publikować.
- Aktualizacja materiałów: trilinear i anizotropia atlasów istniejących rigów, przytłumiona specularność futra, UV teksturowanej skórzanej obroży Kluski. Po rozmowach animacje wracają do idle; zachowano oryginalne rigi, atlasy, skalę i pipeline Built-in.

## Nowe menu i dziennik terenowy
- Usunięto ekran ogłoszeń i administracyjny nagłówek. Zastąpiono je okładką autorskiej ilustracji, krótkim wprowadzeniem do zniknięcia Piotra, animowanym znacznikiem czasu, wyraźnym wznowieniem/nową przygodą i zwijanymi opcjami. Układ zmienia kolumnę na dwie kolumny w szerokim widoku. Ilustracja to oryginalna grafika proceduralna, bez fotografii prywatnych.
- Torba i tropy: dolny panel dopasowany do treści, ograniczony wysokością ekranu, karty z ikonami oraz czytelne stany zaznaczenia. Dotychczasowe akcje i zapis pozostają bez zmian.
- Dwa krótkie polskie nagrania z AI Voice Generator (zapowiedź, morał) jako lokalne OGG i dokładne transkrypcje, aktywowane kliknięciem; bez kosztownego API w grze. Humor o zakupach, ekspertach internetowych i codziennych absurdach zamiast powtarzanych tekstów o spółdzielni.
- Weryfikacja rzeczywistej kompilacji, układu pion/poziom, torby i zachowania nagrań wymagana przed uznaniem publikacji za ukończoną.

- Pierwszy build nowego menu przekroczył budżet 30 MiB (31 782 420 B). Zmniejszono limit importu atlasów dwóch niewielkich rekwizytów (apteczki i lampy) do 512 px, pozostawiając tekstury źródłowe, postacie, grafikę menu, nowe głosy i limit WebGL bez zmian. Ponowny build ma potwierdzić realny rozmiar.

- CI wykazało, że dotychczasowe proste metadane importu 512 px nie zmieniły faktycznego rozmiaru tekstur. Dlatego dwa małe atlasy rekwizytów przeskalowano fizycznie z 1024² do 512² (oryginały w historii Git). Zachowano budżet 30 MiB, okładkę, postacie i wszystkie nagrania.
- Zapowiedź oraz morał otwierają tekst tylko na życzenie; przy wyłączonym lektorze pozostają dostępne do czytania, po włączeniu głosu odtwarzają nagranie przy kolejnym kliknięciu bez ponownego wejścia w menu. Dźwięk jest przerywany po schowaniu tekstu.

- CI i faktyczne WebGL dla e952280 przeszły. Na ekranach telefonu i w poziomie nowa okładka, rozwijana zapowiedź i opcje wyświetlają się poprawnie. W widoku torby wykryto zbyt wąski przycisk MORAŁ; wymuszono czytelną minimalną szerokość i brak zawijania. Konieczna weryfikacja ostatniego commitu przed publikacją.

### Kluska, gwizd i list Burka
- Pies bierze pod uwagę wskazany zapach również poza dawnym zasięgiem 17 m. Omija kolizje, czeka na Joannę i wskazuje kierunek. Wskazówki respektują ustawienie gracza. Chód i bieg reagują na rzeczywiste przemieszczenie.
- Obok stolika z listą pojawia się gwiżdżący grzyb z autorskim modelem i dźwiękiem. Zjedzenie uruchamia jednorazową, pomijalną scenę. W torbie pojawia się ślad atramentu. Kluska prowadzi do skrzynki na drugim podwórzu. Sposób przekazania listu Halinie wpływa na finał.
- Bombel wyjaśnia 0,5, szyfr pozostaje zgodny z zapisem. Kamera przetrwa przejście do urzędu. Dodano spotkanie z Piotrem, animacje i torbę z piekarni. Użyto dostępnych rigów, polskiego TTS i napisów.
- Lokalnie 472 kontrole domenowe (w tym objazd, blokada, przełączanie tropu, zapis i obie decyzje) i weryfikacja struktury Unity przeszły. Test fizycznego telefonu i pełnego przejścia fabuły pozostają osobne od testów CI.

### Doprecyzowanie Kluski i pierwsze nagrania dialogów
- W zapisach z 4/5 tropów cel pokazuje bezpośrednio „TROP Z KLUSKĄ”, bez szukania polecenia w torbie. Ten sam przełącznik steruje przywołaniem, z zachowaniem wyłączności aktywnego zapachu. Węch ignoruje nieaktywne zadania, a po odwołaniu pies przez chwilę wraca do Asi zamiast natychmiast podejmować trop ponownie. Ruch sprawdza realne podparcie pod łapami i zatrzymuje się przed przeszkodą, jeżeli nie ma przejścia.
- Dodano pięć polskich nagrań AI Voice Generator dla Haliny, Bułeczki i Wieśka (dokładne transkrypcje, krótkie skompresowane OGG); pozostałe dialogi nadal korzystają z istniejącego bezpłatnego głosu urządzenia. Pełny dubbing pozostaje oddzielnym zadaniem z kontrolą budżetu WebGL.
- Dodano kontrole domenowe dostępności tropu i poprawnego powrotu do innych zadań oraz współrzędne psa i przycisku w diagnostyce WebGL do rzeczywistych testów mobilnych. Publikacja po buildzie i weryfikacji rozgrywki.

### Dubbing lokalny oraz żywy park — następny pakiet
- 124 dokładne nagrania AI Voice Generator (wypowiedzi i odpowiedzi, przerywniki Kluski/Piotra, intro awaryjne oraz trzej nowi mieszkańcy). Każde nagranie w osobnym zahaszowanym OGG, ładowanym z tej samej wersji Cloudflare na żądanie; nie powiększają Unity .data. Lokalny głos urządzenia pozostaje awaryjną opcją, napisy i regulacja głośności/tempa pozostają dostępne. Jedna wstępna kwestia Wieśka została zakolejkowana przez dostawcę i nie ma jeszcze pliku do pobrania. Nie przypisujemy jej do żadnego innego nagrania. Kwestie menu, teściowej i wcześniejszych świadków pozostają w Unity Resources.
- Nowi mieszkańcy parku: Ada, Mirek i Irena, własne trasy i dialogi. Wykorzystują już dostarczone rigowane modele, bez nowych ciężkich siatek. Rozmowy podają naturalne wskazówki na temat osiedla, bez zmiany fabularnych zapisów. Roślinność nieregularna, jeden współdzielony mesh pnia i jeden koron, tekstura trawy, poprawione rozmieszczenie krzewów i fizyczne ławki. Animacje wolnego kroku i ruchu gracza korzystają z płynnych zmian prędkości oraz clamped frame step; NPC spoza kadru nie muszą aktualizować transformacji kości.
- Przed publikacją: trzy testy JS odtwarzacza i indeksu, faktyczne odtworzenie i przerwanie OGG w lokalnym Chromium oraz stamp/check manifestu z 124 klipami zaliczone w osobnej próbie. Wymagany rzeczywisty build Unity/WebGL, testy mobilne parku i regresja Kluski, pomiar raw/Brotli (bez zmiany limitów). Próba wyłączenia wyłącznie fabrycznego splash Unity 6 przy pozostawieniu własnego intro/loadera LOBO: zysk zostanie oceniony na kompilacji, nie zakładamy go z góry.

### Dom, finał i komediowe zdarzenia w parku
- Przerywnik wspomnieniowy po odnalezieniu szalika i domowy epilog po decyzji finałowej: odrębny, oświetlony plan 3D z kuchnią, czajnikiem, telefonem, bułkami, oknem, miską, rigowaną Asią, Piotrem i Kluską. Cztery kadry na scenę, ekspozycja światła, delikatne wygaszanie, gesty i ruch aktorów, dokładne polskie głosy, tempo dostosowane do długości plików i ustawienia szybkości lektora. Można pominąć bez utraty stanu i bez przesunięcia bohaterki w świecie. Spotkanie z Piotrem w urzędzie otrzymało dodatkowy plan szeroki.
- Leon i Marek: interaktywni muzycy parkowi, akordeon 3D z ruchomym miechem, oryginalny krótki syntetyzowany motyw, dobrowolny wirtualny napiwek 5 zł lub taniec/bis. Bez rzeczywistych płatności. Janusz i Waldek: komediowa szarpanina o siatkę z bułkami, prawdziwa animacja ramion i odskok, wybór ugody/rozstrzygnięcia; gracz nie otrzymuje obrażeń. Wszystkie zdarzenia dobrowolne, zapisane w osobnych polach, bez wpływu na główną zagadkę.
- 12 par losowych rozmów i 10 nowych komentarzy Asi, ograniczenie powtórek, krótkie czytelne dymki w świecie; konwersacje ustępują dialogom gracza, bez nakładania mowy. 55 nowych dokładnych OGG w istniejącym lokalnym, zahaszowanym pakiecie (łącznie 179), bez dodawania głosów do Unity .data. Wszystkie nowe nagrania gotowe, poprzednia nierozwiązana kwestia Wieśka nadal korzysta z fallbacku.
- Kontrole domenowe zapisu, jednorazowego odtwarzania i bezpiecznego rozwiązania parkowych wydarzeń; przed scaleniem konieczny rzeczywisty build i test przerywnika, pominięcia, finału, muzyków oraz zachowania Kluski. Nie zmieniono limitów WebGL/Cloudflare.

- Weryfikacja rzeczywistego WebGL (telefon 390 × 844): parkowy duet, ugoda i epilog zapisują stan. Wykryto ucięte postacie w pionowym szerokim kadrze mieszkania; dopasowano kamerę do proporcji ekranu, przedłużono podłogę i poprawiono orientację napisu. Zmiana wymaga ponownego buildu i potwierdzenia kadru.

- 26.12: PR #76 (f567072) scalony wcześniej do Main. Zintegrowano oba zestawy zmian: nowe zadania, krasnale i grafikę #76 oraz sceny domowe i komedię #75; w UpdateEstate zachowano aktualizację obu systemów. Ponowny build i test zintegrowanej gałęzi wymagane przed publikacją.

- #76: CI WebGL skompilował, lecz test ruchu po intro odnotował pozycję z=83.8856, y=2.298 zamiast okolic z=-12. Kopuła nieba ma środek z=-52 i promień 135 m (granica z=83). Collider pozostawał aktywny w klatce tworzenia CharacterController, bo Destroy jest odroczone. Wyłączono natychmiast kolizje kopuły i dekoracji przed skalowaniem; dodano asercję pozycji startowej w teście Chromium. Wymaga potwierdzenia na nowym buildzie.

- Rzeczywisty build poprawki 044510b: start Asi x=0, y=0.045, z=-33.3, focus estate-list, Kluska na ziemi; kolizja nieba usunięta. Nowa asercja błędnie zakładała domyślną pozycję z=-12 sprzed inicjalizacji osiedla. Poprawiono na z=-33.3 zgodnie z InitializeEstate i faktycznym stanem.

### Następny pakiet: jakość obrazu, czytelność i codzienność wielkiej płyty
- Ustalony styl: realistyczno-stylizowane nocne blokowisko Wrocławia, chłodne niebo i ciepłe mieszkania, satyra z drobnych codziennych sytuacji; Unity Built-in, bez migracji i zależności.
- Analiza rzeczywistych GLB: Joanna 11 999 trójkątów / 15 887 wierzchołków, Kluska 10 000 / 10 802, Piotr 12 574 / 11 681. Oryginalny materiał glTF jest dwustronny, a zastępował go Standard. Zachowano dwustronny shader glTFast i PBR (metallic 0, roughness .84-.91), z dotychczasowym atlasem i fallbackiem. UV padding poszerzono bez zmiany mapowania i rozmiaru atlasu (Joanna i Kluska 1024, Piotr 512); odpowiednio 255396, 290296, 52968 pikseli poza trójkątami uzupełniono najbliższym kolorem z wnętrza. Siatki pozostają oryginalne — otwarta geometria skanowanych modeli nadal wymaga prawdziwej retopologii, nie deklarujemy nowych wielokątów.
- Gait: filtr prędkości, osobne progi wejścia/wyjścia idle/walk/run i faza zachowywana przy zmianie animacji, dłuższe blendowanie; nie zmieniono nawigacji ani mechaniki zapisów.
- Ultra PC może osiągać rzeczywiste 8294400 pikseli (4K) także z okna 1366×768; ograniczony 3× DPR i budżet. Telefon może wybrać adaptacyjne HD+ (limit trybu High). Płynność: obniżenie po dwóch wolnych oknach pomiaru, powrót jeden krok po trzech stabilnych, bez podnoszenia ponad wybór gracza; cienie adaptacyjne. Nie ma gwarancji 4K/60 FPS na każdym urządzeniu.
- Detale świata: teksturowane okna z firanami i odbiciami w istniejących batchach, zróżnicowane balkony (doniczki, pranie), ostrzejsze proceduralne fasady 512, anizotropowe filtrowanie, tabliczki codzienności. Zamiast nieprzezroczystych cylindrów latarni rzeczywiste najbliższe 2–3 światła; nieregularne kałuże bez metalicznego czarnego dysku. Wyłączanie tylnych stron napisów zapobiega nakładaniu lustrzanego tekstu. Zmniejszono prześwietlenie domowego filmu.
- Test polityki skalowania zaliczony lokalnie; wymagany build i realne kadry porównawcze w osiedlu/parku/filmie, animacja, zachowanie Kluski. Limit .data 30 MiB, pojedynczy asset CF 25 MiB bez zmian. Nie deklarujemy ukończonego renderingu przed kompilacją.

### Następny pakiet: rzeczywista naprawa powierzchni modeli, głębia i populacja
- Korekta siatek GLB istniejących Asi, Kluski i Piotra: dopasowanie wzajemnych krawędzi o zbliżonych położeniach, normalnych i wpływach kości; zszyto odpowiadające sobie pozycje i wagi skórowania bez zmiany UV, liczby trójkątów, hierarchii kości ani klipów. Automatyczna kontrola odrzuca zdegenerowane/odwrócone ściany i nowe krawędzie non-manifold. Geometryczne otwarte krawędzie przed/po: Joanna 15551→10917 (−30%), Kluska 10460→5304 (−49%), Piotr 10306→4392 (−57%). Non-manifold 0→0. Przemieszczenia maks. 9.766/6.574/6.262 mm. Statyczne porównania renderowane w Blenderze; wymagane sprawdzenie skinningu i ruchu w Unity. To poprawa części szczelin, nie pełna retopologia ani nowy fotorealistyczny model, liczbę wielokątów zachowano żeby nie przekraczać .data.
- Dodatkowe nachylenie tułowia w ruchu zależne od przyspieszenia, z przywracaniem poprzedniej pozy przed ewaluacją animacji, bez kumulacji rotacji. Światło kierunkowe chłodnej nocy, cienie adaptacyjne z krótkim zasięgiem i restoration ustawień Tajnych Akt; proceduralne miękkie cienie pod bohaterką, Kluską i bliskimi NPC ograniczone budżetem i odległością. Bez nowych tekstur binarnych dla efektów.
- Zebrano duplikaty: jedna Halina w pierwszym podwórzu, jeden Bombel i jeden Michał na Bulwarze Ikara; opcjonalne dialogi Ikara zachowane jako dodatkowe ścieżki rozmów na tych samych postaciach, bez reszty klonów oraz bez zmiany starych bitów postępu. Sąsiad z anteną nazwany Tadeuszem, dalsi parkowi mieszkańcy Marian, Krzysiek, Jola, Rafał mają różne imiona. Zenek zamiast jasnego modelu zastępczego ma istniejący teksturowany model roboczy. Teściowa, kurier i Bombel przeniesieni na Bulwar, sąsiad patroluje przejście, Michał niedaleko tablicy, Tomasz patroluje głębszy park; jego wskazówka jest przy parkowej ławce. Sprzedawczyni przy sklepie, Halina i Wiesiek pozostają w początkowym rejonie dla głównego śledztwa. Dodano konkretne wskazanie miejsca przy braku tropów garażu.
- Dymki: drugi kierunek obrotu zgodny z przodem TextMesh, mniejsze, zawijane do 29 znaków w wierszu, bez powielania wypowiedzi Asi nad głową i w dolnych napisach, ograniczenie dystansu. Fizyczne rozmowy i postęp pozostają niezależne od grafik; wymagane realne testy podwórza, przejść, obu zadań Michała, śladu Tomasza, cieni oraz budżetu WebGL. CI niezaliczone nie podlega publikacji.

- Uzupełnienie po screenie gracza 01:30: automatyczne czarne dymki w świecie usunięto całkowicie, nie tylko odwrócono. Rozmowy przypadkowe pozostają głosowe, a otwierane przez gracza panele dialogów, cele i napisy przerywników pozostają czytelne. Pasek „Napisy na żywo” Androida, który transkrybuje dźwięk odrębnie, jest funkcją systemową poza kontrolą WebGL; gracz otrzymał instrukcję wyłączenia.

- CI #78 wykryło pozostawione odwołanie do usuniętego dymku przy starcie przerywnika (CS0103). Usunięto wyłącznie nieaktualną instrukcję i dodano regresję sprawdzającą obie części klasy. Ponowny WebGL musi potwierdzić kompilację.

- Zrzut z prawdziwego WebGL #77 przy południowej granicy parku potwierdził: tył tablic jest niewidoczny, ale od przodu pływający tekst potrafił zasłaniać kamerę. Obie inskrypcje umieszczono na wewnętrznej powierzchni muru (z=-112.14, obrócone o 180°, oddzielne wysokości i mniejszy rozmiar); szyldy ukrywają się też w promieniu 1.5 m od kamery. Wymaga porównania na aktualnym buildzie.

### Pakiet następny: mieszkańcy z charakterem i sekret parku
- Main ad3d1ef zawiera #77–78 (oba testy ręczne WebGL zaliczone: szyldy i obydwa zadania Michała, 186 hashy). Publikacja publiczna jest sprawdzana osobno.
- Bombel: istniejący rig i klipy, nowa przestrzenna sylwetka z cięższym brzuchem, szerszym tułowiem i biodrami; spójna deformacja powierzchni ubrania i skóry, bez zmieniania kości, UV i indeksów. Większy collider, bordowa góra, granatowe spodnie. Urealnienie normalnych Bombla, Michała i sąsiada bez dodawania wielokątów lub nowych ciężkich assetów. Michał ma miedzianorude włosy, zieloną koszulę i ciemne spodnie. Sąsiad z góry ma własną kolorystykę i dodatkowy absurdalny dialog ENIGMA, zachowuje dotychczasowe poszlaki.
- Tomasz C.: czarne ubranie oraz własny mesh otwartego płaszcza z fałdami i podszewką, przymocowane do bioder, klapy do klatki piersiowej; cztery pasma długich włosów związane z kością głowy. Usunięto sztywne kapsuły na całym ciele. Nie zmieniono istniejącego zadania ani ścieżki patrolu.
- Lis: płynne, łączone pierścieniami organiczne siatki korpusu, wydłużony pysk, trójkątne uszy, jasny brzuch, cztery ruchome łapy i puszysty ogon z jasnym końcem. Faza chodu zależna od przebytej drogi, dotychczasowa droga patrolu, nagrody i zapis zachowane. Geometria tworzona w runtime, bez nowych plików tekstur.
- Oryginalny sekret przy krawężniku parku: żeliwna krata, czerwone oczy (spokojne, nieregularne mruganie), kołyszący się czerwony balonik ze sznurkiem. Interakcja z Kluską w pobliżu uruchamia ostrzegawcze szczeknięcie i dodaje jedną poszlakę do dziennika; brak możliwości powielania i wpływu na fabułę główną. Pole v1 zapisu dodane wstecznie zgodnie. Testy domenowe i statyczne dodane; wymagany build i rzeczywisty test przeglądarkowy.

- CI: testy C# nowych mechanik zaliczone. Kontrola struktury wymagała literalnej nazwy „czarny płaszcz”; istniejący nowy mesh nazwano zgodnie z kontraktem. Ponowny WebGL i kontrola wymagane.

- Test rzeczywisty #79: panel studzienki działał i zapisał parkDrainFound=true, oba dialogi Michała zachowały ich flagi. Lis wygląda i porusza się zgodnie z nowym modelem, lecz przy pierwszej próbie dotknięcia uciekł zanim akcja została wykonana, a dalszy pościg blokowali sąsiedzi. Dodano naturalną reakcję zaskoczenia: tylko gdy gracz widzi lisa w zasięgu 3,6 m, lis na 1,35 s zatrzymuje łapy i spogląda na gracza, potem ucieka; cooldown 5,5 s. Zasady nagrody i zapisu bez zmian. Wymaga powtórzenia kliknięcia i kompilacji Unity.

### Nocny dyżur • Gądów
- Baza main e6a6c76. Za parkiem (przejście x=4..8) kolejne 53,5 m do z=-165. Sklep, kościół, cmentarz i klatka 7C z piwnicą na poziomie gruntu. Własne detale grupowane po materiale. Odrębne trasy zakupów i dyżuru Ireny i Mirka. Bez nowych plików binarnych.
- Torba → Kluska • komendy. Wystawiony klucz jest pod niską kratą. Aport ma osobne stany szukania, niesienia i przekazania. Dokumenty 19:51 i 20:08 odblokowują zagadkę, kalka z warsztatu umożliwia obejście rachunku. Rozstrzygnięcie zmienia dialog i epilog. Pola dodane do zapisu v1, bez migracji głównej gry.
- Testy logiki i struktury lokalne. Do sprawdzenia WebGL, trasa psa i sterowanie mobilne. Animacja głowy na istniejącym szkielecie. Brak pomiaru na sprzętowym Androidzie.
- Dodatki: bileterka Pola, kinooperator Felek, trzy rekwizyty i aktywowany projektorem animowany tramwaj. Własne bryły i parodystyczne kwestie, bez zewnętrznych plików. Zapis kolekcji i seansu.

### Światło i panorama całego Adventure 3D
- Baza main c04252a (#80). Poprzedni promień 135 m wykraczał poza far clip 90 m. Panorama dopasowana do 80 m, gwiazdy jako jeden mesh zamiast 70 sfer, dwa zbiorcze meshe okien i bloków. Osobne zwalnianie siatek menu.
- Menu: korekta mnożenia kolorów tekstur i emisji, filtracja. Gra: chłodne odbicia światła, cieplejsze cienie, asfalt, faktura cegły i witraże. Stacja: szkło i klosze. Urząd: sufit, świetlówki, odtworzenie cieni kontaktowych po zmianie sceny. Bez nowych plików danych i bez zmiany zapisów.
- Kontrola struktury i diff OK. Wymaga kompilacji i testu obrazu. Brak pomiaru sprzętowego FPS.
### Dodatkowe głosy • Gądów / kino / studzienka
- 17 nowych polskich nagrań AI Voice Generator dla konkretnych istniejących kwestii NPC i zagadek z #79–80; 179 dotychczasowych klipów pozostaje bez zmian. Nowe nagrania są w jednym wersjonowanym, weryfikowanym pakiecie OGG poza .data, bez dodatkowej usługi w czasie gry. Nie zmieniono limitu 200 plików ZIP ani 30 MiB Unity .data.
- Testy lokalne odtwarzacza: 6/6 (hash OGG, brak duplikatów, wybór nagrania, anulowanie, wersjonowanie, fallback); rzeczywisty izolowany test Chrome na mobilnym dotyku odtworzył pakiet i skutecznie przerwał głos. Pełny WebGL i test gry wymagane przed publikacją. Naprawiono także rozbieżność lokalnych/globalnych współrzędnych aportu #80 (root +220), ustawienie Kluski po wznowieniu i unikanie psa przez NPC; nowy test regresji kodu.
- Integracja #81: podczas testu lokalnego WebGL c04252a w emulacji Androida (390×844, izolowany zapis przy kracie) potwierdzono brak klucza po PRZYNIEŚ. Włączono istniejącą korektę współrzędnych z 7a1e4fd oraz nagrania. Dodatkowe latarnie korzystają z tego samego limitu aktywnych świateł. Publiczne c04252a potwierdzone 186/186 sum. Wymaga ponownego sprawdzenia aportu na nowym buildzie.
- W teście 390×844 potwierdzono zapis obu dokumentów (maska 1 → 3). Poprawiono widoczne na obrazie przenikanie szyldów przez ściany, pełny dysk zastąpiono obrysem, dopracowano kasę, księgę i tylną ścianę nawy.
- Napisy Adventure: przełącznik „Większe napisy”, czytelniejsze podpowiedzi i odpowiedzi, czas komunikatów zależny od długości. „Tylko napisy” pozwala przeczytać rozmowy otoczenia w istniejącym pasku. Osobny oryginał tekstu dla lektora, znaki spoza fontu zastępowane na ekranie. Bez dublowania imion na dotyku.

- Kolejny pakiet: 13 nowych nagrań AI Voice Generator dla kina, zagadek 7C, Felek i Pola. Łącznie 209 kwestii (179 osobnych + 30 w jednym pakiecie). Zachowano wszystkie 17 poprzednich nagrań pakietu bit w bit, test hostingu odczytuje aktualną nazwę z kredytów. Bez zmian limitu artefaktu i danych gry.

### Drugi pracownik techniczny
- Kluska może przytrzymać wagę w 7C, a Asia obsłużyć zamek. Nadal potrzeba obu dokumentów i klucza. Po otwarciu pies wraca, osiągnięcie zostaje w dzienniku. Cel dzielnicy zmienia się przy bramie parku. Podążanie psa uwzględnia szerokość drzwi i odsunięcie od lady, szafki i pulpitu.
- Wspólny ruch sąsiada, teściowej i kuriera oraz dotychczasowych spacerowiczów. Zróżnicowane przerwy w trasach, kontrola drogi kapsułą, gesty i kwestie zależne od tropów, seansu lub Kluski. Lokalnie 531 testów C#, 25 hostingowych, struktura i diff OK.
- WebGL c04252a, testy na osobnych pozycjach zapisu w Chromium Android 390×844: dokumenty, otwarcie drzwi 7C, zebranie rekwizytów (1/3/7), uruchomienie seansu i zapis cinemaShown=true. Nie jest to pełne przejście. Wymaga powtórzenia aportu na pakiecie łączonym.

### Sabat Gądowski
- Cztery postacie z zagęszczonego parku przeniesione na trasy między sklepem, pasażem i placem kościelnym. Każda ma interakcję, własne tempo, przystanki i wskazówki. Postacie kluczowe dla poprzednich zadań pozostają w ich rejonach.
- Za kryptą pod zachodnim murem Wanda, Lidka i Bronka prowadzą zebranie. Reużyte trzy rigi, proceduralne kapelusze i miotły, kocioł z animowanymi iskrami, oświetlenie w ramach budżetu pobliskich lamp. Trzy zeznania w dzienniku i jednorazowy werdykt. Błąd nie blokuje Piotra ani 7C. Zachowanie starych zapisów.
- 535 testów C#, 25 hostingowych, struktura i git diff --check OK. WebGL i próba spotkania w przeglądarce do potwierdzenia.
- Rozmowy w całej przygodzie: dodatkowe pary, kwestia i odpowiedź dopasowane do stanu sprawy, widoczność obu rozmówców, pauza w spacerze, zwrot do rozmówcy, gest i przerwanie po odejściu. Przy samotnych lokacjach komentarze Asi z reakcją psa. Sprzedawczyni przeniesiona poza kolider pawilonu. Nagrania pozostają dla rozpoznanych kwestii, pozostałe korzystają z lektora systemowego lub ręcznie wybranego trybu tekstowego. Testy hostingu i głosu 31/31.

- Test #83: WebGL touch, zeznanie Lidki i głos przy kotle zapisane (covenClues=7, covenVerdict=2); regresja aportu przeszła (parishEvidence=7, dogCarrying=false). Artefakt ujawnił zasłonięcie kamery przez koronę drzewa przy kotle; dwa drzewa przeniesione pod zachodni mur, bez usuwania roślinności. Wymaga sprawdzenia aktualnego WebGL.

- Sabat: nagrano 15 dodatkowych polskich kwestii z głosami Fancy (Wanda), Crisp (Bronka), Delicate (Lidka), Clear (moderator). Zeznanie jest idempotentne, odpowiedź świadkini zależy od tego, czy zebrano komplet; po komplecie zawsze wskazuje kocioł. Parkowanie i werdykt nie zmieniają reguł zagadki. Łącznie 230 nagrań (179 osobnych + 51 w pakiecie), wszystkie 209 wcześniejszych zachowane bit w bit.

- Żywe rozmowy: 4 nowe kwestie Joanny/Asi (dotychczasowy Clear), opowieść Haliny (Delicate) i Wieśka (Deep) spod fryzjera na Ikarze. Po odnalezieniu Piotra Asia nie komentuje dalszego szukania. Reakcje kontekstowe wymagają odpowiedniej pary rozmówców; rzeczywista treść ma 180 s przerwy przed powtórką, po wyczerpaniu dostępnych wariantów zostaje cisza. Istniejące dialogi, zapisy i zadania bez zmian w mechanice.

### Kontakt stóp z podłożem
- Pomiar źródłowych skinned GLB w Blenderze wykazał, że w chodzie Asi podeszwa w pierwszej klatce znajduje się ok. 12,5 cm nad pozycją spoczynkową; w biegu maks. ok. 15,7 cm, a kontroler ma dodatkowo skinWidth ok. 4,5 cm. To wyjaśnia lewitowanie nawet gdy root jest uziemiony. Dla psa źródłowa siatka w animacji schodzi ok. 1,4–2,6 cm poniżej spoczynku.
- Dodano zmierzone profile kontaktu (33 próbki na fazę animacji) dla wszystkich 12 rigów, interpolację przejść, jednorazową kalibrację skutej siatki na rig oraz ograniczony raycast pozwalający uwzględnić wysokość rzeczywistego podłoża. Przesuwany jest wyłącznie model wizualny; kontrolery, nawigacja, tropy i zapis pozostają bez zmian.
- Test regresji profili i przypisania rigów; przed publikacją pełny WebGL oraz rzeczywiste porównanie nieruchomej postaci i czytelnego chodu.

### Wygładzanie renderu i śpiący grzyb
- Proceduralne tekstury powierzchni wcześniej wywoływały Apply(true), ale nie alokowały mipmap. Dodano rzeczywiste łańcuchy mipmap, filtr trójliniowy i anizotropię; detale okien, betonu, kostki i nawierzchni placu generowane w 256 px zamiast 160–192 px.
- Ustawienia Adventure niezależne od głównej produkcji: profil renderu przywraca MSAA 2×/4× odpowiednio do sprzętu, cienie i filtrowanie anizotropowe (zachowanie wcześniejszych ustawień po wyjściu). Wyższa rozdzielczość automatyczna/HD w istniejącym limicie pikseli, automatyczny downgrade po spadku FPS. Tekstury istniejących skinned rigów filtrowane w zależności od dostępności mipmap, bez usuwania animacji/modeli.
- Śpiący grzyb: usunięto wyłącznie powtarzalny gwizd, dodano unoszące się znaki zZzZ… skierowane do kamery, z ograniczeniem dystansu i widoczności. Zjedzenie grzyba, przerywnik i zapis pozostają zgodne. Dźwięki innych postaci, lokacji i dialogów bez zmian.
- Przed publikacją testy WebGL i rzeczywista kontrola wyglądu oraz interakcji. 


### 26.12.2026 — Ultra surface i światło (gałąź weryfikacyjna)
- Dodano proceduralne, współdzielone mapy detali powierzchni dla betonu/tynku, metalu, drewna, tkaniny i zieleni. Materiały bloków, rekwizytów, rur, fasad oraz płaszcza dostają właściwy typ faktury bez mnożenia rendererów.
- Tekstury rosną wraz z profilem jakości: do 1024 px na Ultra/PC, do 512 px na High oraz ograniczone rozmiary na urządzeniach kompaktowych. Tekstury są zwalniane wraz z lokacją; bez nowych assetów binarnych i bez zewnętrznych usług.
- Zwiększono czytelność nocnego oświetlenia: jaśniejsze odbicie nieba i gruntu, mniej gęsta mgła, jaśniejsze światło kluczowe i mniejszy shadow normal bias. Zachowano klimat nocnego Wrocławia i Built-in Render Pipeline.
- PR wymaga pełnej weryfikacji kompilacji Unity/WebGL, testów struktury, rzeczywistego smoke w Chromium, zrzutów obrazu oraz budżetu pamięci/FPS. Nie publikować przed pozytywnym wynikiem.


### 26.12.2026 — Relief materiałów (gałąź weryfikacyjna)
- Każda rodzina materiałów osiedla ma własną, okresową mapę normalną w przestrzeni tangentowej. Relief jest liczony lokalnie z funkcji wysokości, bez pobierania tekstur w runtime.
- Mapa normalna jest liniowa, z mipmapami i filtrowaniem anizotropowym; używa wspólnego tilingu z albedo. Siła reliefu jest ograniczona osobno dla metalu, drewna, tkaniny, betonu i zieleni, aby nie uzyskać efektu gumy lub plastiku.
- Rozdzielczość map normalnych jest limitowana niezależnie od albedo: 512 px na High/Ultra PC, 256 px na urządzeniach kompaktowych, 128 px na profilu niskim. Tekstury są zwalniane przy wyjściu z lokacji.
- Zachowano Standard shader/Built-in RP, brak dodatkowych rendererów, colliderów, paczek zewnętrznych i usług.
- Wymagany test WebGL i ocena zrzutów obrazu; w razie artefaktów lub wzrostu czasu inicjalizacji należy skorygować siłę/rozmiar map, a nie podnosić bezwarunkowo jakość.


### 26.12.2026 — Struktura ulicy i chodników (gałąź weryfikacyjna)
- Dwa chodniki otrzymują segmentowane krawężniki oraz dylatacje dzielące płaskie pasy betonu na czytelne płyty.
- Dodano dwa wpusty deszczowe w rynsztoku; kratki mają osobną, kontrastową geometrię.
- Powtarzalne elementy są scalane do czterech siatek i współdzielonych materiałów. Brak dodatkowych obiektów na każdy segment, colliderów i zmian w nawigacji lub kolizjach gracza.
- Przed scaleniem wymagany pełny Unity WebGL, smoke test w Chrome i kontrola zrzutów obrazu; w razie kolizji wizualnej lub spadku wydajności należy skorygować pozycje i liczbę segmentów.

### Przebudowa interfejsu po uwagach mobilnych
- Menu przygody: żywy kadr 3D zamiast statycznej planszy, kompaktowy postęp 2×2, krótkie przyciski bez łamania słów. Zwiastun to 16 sekund trzech animowanych ujęć kamery z osobnymi podpisami i dotychczasową nagraną narracją, można pominąć bez rozpoczęcia/zmiany zapisu.
- Jeden panel ustawień zarówno przed grą, jak i z przycisku OPCJE w grze (Esc na PC). Cztery zakładki, zamknięcie bez utraty zapisu. Jakość renderowania i dźwięk działają od razu; większe detale materiału po ponownym wejściu. Przyciski dotykowe nie sterują Asią przy otwartym panelu. Na telefonie wyświetlany rzeczywiście dostępny profil grafiki.
- Okno rozmowy: ograniczona i dostosowana do orientacji szerokość, czytelny nagłówek, odpowiedź oddzielona od wyborów, numerowane wielowierszowe przyciski 44 jednostki, stałe wyjście. Bez zmiany opcji fabularnych lub kluczy audio.
- UI Toolkit: lokalny podzbiór Jost z polskimi znakami i interpunkcją, 20,7 KB, licencja OFL w Jost-OFL.txt; minus ASCII w ustawieniach, bez nowych zewnętrznych usług. Pełny WebGL i rzeczywista kontrola wyglądu/skalowania obowiązkowe przed wdrożeniem.

### Przerywniki filmowe Adventure 3D
- Wspólny filmowy interfejs z nazwą sceny, paskiem czasu, czytelnymi napisami i stale dostępnym pominięciem. Prolog wykorzystuje istniejące wideo i pokazuje postęp; zwiastun z #90 zachowany. Domowe sceny z dodatkowymi rekwizytami i dopasowaniem kadru, sen Kluski oraz odnalezienie Piotra z nowym kadrowaniem.
- Pierwsze rozmowy z Michałem i Bomblem uruchamiają krótkie sekwencje; scena Michała ma osobny plan garażu z dwoma istniejącymi rigowanymi aktorami, radiem, kwitkiem, narzędziami, światłem i czterema ujęciami. Dziennik/tropy nie są zmieniane przez sam film, a po pominięciu lub końcu wraca właściwy normalny dialog.
- Kino po zebraniu trzech rekwizytów ma pełny sterowany kamerą seans z ruchem tramwaju i trzema żartobliwymi kwestiami; można powtórzyć, pominięcie zapisuje seans. Nowe kwestie używają istniejącej ścieżki nagrań lub głosu urządzenia; nie udają nowych nagranych clipów.
- Dwa niezależne bity w dotychczasowym zapisie v1, bez utraty postępu. Testy reguł i weryfikacja rzeczywistego WebGL przed publikacją.

### 26.12.2026 — Joanna: dopasowany skinnowany płaszcz detektywistyczny (PR #91)
- Przegląd rzeczywistego WebGL wykazał, że poprzedni korpus mimo poprawionej orientacji normalnych był sztywną zamkniętą bryłą, o nieprawidłowym kołnierzu i zielonym ubraniu przenikającym przez osłonę.
- Zamiast proceduralnego korpusu i kapsuł rękawów dopasowano oryginalny Joanna.glb i atlas odzieży: 206 nowych wierzchołków/246 trójkątów na dwie rozcięte poły, rzeczywiste klapy, pas, guziki i klamrę. Zachowano oryginalne dopasowanie barków i rękawy, twarz, włosy, spodnie, akcesoria, liczbę materiałów i wykonanie animacji. Nie powstały dodatkowe collidery ani draw calle.
- Test geometrii sprawdza istniejące atrybuty i indeksy modelu oraz bajty animacji przez SHA-256, normalizację wag, rozdzielne otwarte poły i ich orientację. Lokalne rendery modelu z przodu, tyłu, boku oraz w animacjach chodu i biegu potwierdzają nowy krój.
- Pierwsze CI WebGL przekroczyło surowy limit 30 MiB o 1940 B. Usunięto z pakietu wykonywalnego wyłącznie nieużywane teraz tekstury starej proceduralnej bryły; oba źródła i oryginalne pliki .meta zachowano w Unity/ArtSource/AdventureMaterials. Wyszukanie odwołań w kodzie i serializowanych zasobach wykazało, że poza usuniętym generatorem nie występują. Limit niezmieniony; końcowe CI i weryfikacja rzeczywistego gracza w przeglądarce wymagane przed scaleniem.
### 26.12 – nowy projekt menu i film otwierający
- Po negatywnej ocenie #90 całkowicie zmieniono paletę okładki i ustawień Adventure: papier/krem, ciemna zieleń i cegła; kompozycja okładki z żywym planem 3D Joanny i Kluski oraz kompaktowym panelem akcji i rozwijanym postępem. Na komputerze układ dwukolumnowy, na telefonie pionowy; dawne ciemnoniebiesko-bursztynowe karty nie są używane w tych dwóch widokach.
- Nowy film **adventure-intro-95f958e26739.mp4**, 1280×720, 20 fps, 34,4 s, H.264/AAC, 6 217 029 B; SHA-256 95f958e26739ba8d9981c9129a4c0b3cf78032e780ef4c08abef7d5a52fdb5ba. Wyrenderowano 688 klatek z dziewięcioma animowanymi scenami 3D na lokalnych licencjonowanych modelach LOBO; narrator AI Voice Generator (Deep, 33,696 s), korelacja dekodowanego dźwięku 0,9999, kontrola dziewięciu kadrów i pełnego dekodowania. Bez muzyki i zewnętrznych usług podczas odtwarzania. Wspólny film na przycisku ZWIASTUN i w nowej grze. Zwiastun wraca do menu bez naruszania zapisów, nowe uruchomienie prowadzi do rozgrywki, wznowienie nie odtwarza filmu. Przy wyłączonym audio wyświetlane ręcznie przygotowane zsynchronizowane podpisy, bez automatycznej transkrypcji.
- Ustawienia: osobna jasna stylistyka, znaczenie każdego przełącznika i regulatora, profil jakości z opisem kosztu i adaptacyjnej rozdzielczości, głośność i tempo dialogów, kamera i sterowanie. Ograniczony ruch kamery domyślnie włączony dla Adventure (klucz lobo.adventure.motion_reduced), zapisuje wybór i nie narusza ustawień Tajnych Akt.

- W mobilnym rzeczywistym przeglądzie okładki stół zasłaniał sylwetki. Przesunięto ławkę i mieszkańców poza pierwszy plan, ustawiono Kluskę obok Joanny oraz obniżono cel kamery w pionowym kadrze.

### 26.12 – rozdzielenie wcześniej przesłanego prologu i nowego zwiastuna
- Korekta użytkownika: przycisk ZWIASTUN odtwarza nowy film 34,4 s, zaś START/NOWA PRZYGODA odtwarza oryginalny pionowy prolog 10,208 s (`adventure-intro-9736b60e03ee.mp4`) w identycznych bajtach, z zachowanym dźwiękiem i proporcjami. Wznowienie nie odtwarza żadnego filmu. Ręczne podpisy nowego filmu nie nakładają się na stary prolog.
- Oba niezależne pliki są hashowane i weryfikowane podczas kompilacji i publikacji, bez zwiększania limitu wpisów w ZIP; jedno istniejące nagranie 1,2 s przeniesiono bez zmiany bajtów do pakietu, nadal 230 kwestii.

## 26.12.2026 — Warsztat Michała
- Wspólny model odkurzacza w warsztacie i retrospekcji. Osiem ujęć dialogowych, w tym montaż silniczka, Piotr z Kaktusem i wezwanie sprzed zaginięcia. Nowe scenki sprzedawczyni, dozorcy i sąsiada. Pominięcie prowadzi do rozmowy. Nowe bity zapisu v1 są niezależne od starej sceny radia i dowodów.
- Modele GarageSet i Portraits są autorskie. Źródła w Unity/Tools/Art, Blender 4.3.2. Detale twarzy dopasowane do szkieletów dziewięciu obecnych modeli. Nieużywany plakat przeniesiony do ArtSource. Bez zmian plików MP4, pionowy kadr zwiastuna w Unity, oryginalny prolog.
- Lokalnie 549 kontroli C#, 46 testów hostingu i głosu, struktura OK. Nowe kwestie używają polskiej syntezy urządzenia lub napisów. Test WebGL i publikację dokumentuje CI. Do dalszej oceny zbliżenia, styki dłoni i rekwizytów podczas ruchu oraz fizyczny telefon.
## Bulwar Ikara — godzina dla bloku
- Rozproszenie pięciu znalezisk z pierwszego podwórka bez zmiany indeksów. Detale listy, przesyłki, mechanizmu zegara, przetworów i skrzynki 7C.
- Paczka Zenka, kluczyk przy trasie Ady, zegar w garażu i świadek. Wspólny zwrot daje trzeci wybór w finale dopiero po głównym śledztwie. Osobny sekret ze słoikiem ciszy u Ireny i doręczeniem do 7C.
- Nowe zachowania Zenka, teściowej i Ady na ich trasach. Stan obu zadań w zapisie v1. Lokalne testy domenowe 552 PASS. Do sprawdzenia w rozgrywce dostępność obiektów na trasach i kadry w pionie.

- W połączonym buildzie z #95 ukryto komiksowy napis śpiącego grzyba podczas scenek filmowych, aby nie nachodził na bohaterów. Podczas eksploracji pozostaje dostępny.

- Rzeczywisty przegląd ujawnił zasłonięty promień interakcji paczki przez szafkę. Przesunięto paczkę na wysuniętą półkę odbioru bez kolizji, zostawiając szafkę i drogę Zenka.

## Finały — numer 217 i powrót z bułkami (26.12)
- Scena odnalezienia w Urzędzie Rzeczy Zaginionych wyjaśnia wezwanie z garażu, brak telefonu, kolejkę, raport i sens decyzji. Sześć wypowiedzi Asi i Piotra, dwa plany, ujęcie dossier R-60, tablica 216/217 zmieniana przez bramkę i reakcja Kluski. Bez zmiany warunków śledztwa albo zapisów.
- Powrót do mieszkania: Piotr przynosi torbę, oddaje ją na blat, Asia przypomina o telefonie, na stole pojawia się teczka odpowiednia dla każdego z trzech finałów, Kluska dostaje nagrodę. Pięć ujęć, różne puenty w zależności od wyboru, trzeci finał z zegarem oraz potwierdzeniem zwrotu 60 minut. Oryginalny prolog i zwiastun pozostają bez zmian, wspomnienie w mieszkaniu zachowuje cztery stare wypowiedzi.


### 26.12.2026 — Filmowy HD pass dla Adventure 3D (gałąź weryfikacyjna)
- Menu otrzymuje osobny, jasno nazwany przycisk „FILM WSTĘPNY”. Odtwarza on wyłącznie panoramiczny plik adventure-trailer; po zakończeniu wraca do menu bez naruszania zapisu.
- Panoramiczny film menu otrzymuje powierzchnię renderowania zależną od profilu: 1280×720 jako minimum, 1600×900 dla High i 1920×1080 dla Ultra na urządzeniach niekompaktowych. Na urządzeniach kompaktowych pozostaje 1280×720.
- Prolog nowej gry pozostaje nietknięty: adventure-intro-9736b60e03ee.mp4, jego portretowe 720×1280, IntroStory, IntroCaptionTimes, IntroCaptions, audio, przycisk pomijania i przejście EnterAdventure(false) nie są zmieniane. Render target prologu jest tworzony w oddzielnej gałęzi kodu.
- Wszystkie przerywniki 3D korzystają z jednego profilu filmowego: profilowo ograniczone MSAA/cienie/anizotropia, osobne ustawienie ambientu, fog i światła kluczowego oraz subtelny, odrębny grading dla wnętrz, nocnych plenerów, kina i snu. Wszystkie ustawienia są snapshotowane i przywracane po zakończeniu lub pominięciu.
- Dodano letterbox 2.0:1, cienkie linie akcentowe, delikatny tint sceny, ciemniejszy panel napisów i większy tekst na desktopie, z osobnym rozmiarem dla urządzeń kompaktowych.
- Ujęcia przechodzą płynnie między pozycją, obrotem i ogniskową. Ścieżka blendowania wykorzystuje kontrolę SphereCast, aby nie przenosić kamery przez ściany i modele.
- Izolowane postacie filmowe kierują wzrok na partnera dialogu lub kluczowy rekwizyt. Korekta jest addytywna, wygładzona i nie zastępuje importowanego klipu animacji; po zakończeniu sceny gaze zostaje zwolniony.
- Zachowano oryginalne rigowane modele, animacje i zasoby scen; nie dodano zewnętrznych usług, paczek render pipeline ani losowych modeli. Wymagany pełny Unity WebGL, Chrome smoke i ogląd zrzutów wszystkich typów ujęć przed scaleniem.
## Ikara 15 — piwnica Marka
- Drugie podwórko, wschodnie skrzydło na wysokości z = -49,8. Wejście obok skrzynek. Podest, 16 stopni na wspólnej pochylni dla Asi i psa, komórki i warsztat 04. Poziom -2,56 m. Wysokość wznowienia wynika z położenia na biegu schodów.
- Marek (ojciec Asi) szuka nakrętki. Trzy pytania, kamień do kapusty oraz relikt po rozmowie. Pola metMarek15 i cellarRelic w zapisie v1. Wpis jest zapowiedzią przyszłej misji Cthulhu, nie zmienia dowodów głównych.
- 562 kontrole C#, 48 testów Node, struktura OK. Do przejścia w WebGL: schody w obie strony, kamera i Kluska, chwyt Marka i wznowienie na dole.

## Ikara 15 — Zaległy przypływ
- Podniesienie figurki uruchamia czterosekundowy szum rur, trzy uderzenia i przyciemnienie z falującym brzegiem. Tryb ograniczonego ruchu pozostawia łagodne przyciemnienie bez kołysania. Audio powstaje lokalnie i uwzględnia głośność efektów.
- Stary zapis z reliktem zaczyna od inskrypcji na kamieniu. Zawory są przy komórkach, błąd zeruje ciśnienie. Wybór z Markiem zostawia pieczęć albo uruchamia rozmowę przy domofonie na podeście. Nowe pola zapisu v1 są niezależne od finału Piotra.
- Naprawiono błąd kompilacji CS1503 przy oku figurki. 570 lokalnych kontroli C#, 48 testów Node, struktura OK. Do oceny w WebGL dotarcie do kół, czytelność efektu i odsłuch na urządzeniu.
## Filmowe głosy (26.12)
- Dodano 38 dotąd nienagranych kwestii: 22 AI Voice Generator i 16 Piper TTS (lokalnie, bez kredytów), łącznie 268 nagrań. Zmiany obejmują spotkanie Piotra, trzy powroty do domu, garaż Michała, trzy krótkie scenki świadków, Bombla i kino. Zachowano wszystkie 230 wcześniejszych nagrań oraz dwa niezależne filmy menu/nowa gra.
- Czas ujęć dopasowano do zmierzonych plików audio, a lokalne głosy wyrównano głośnością. Nagrania są nadawane przez istniejący NightVoice; nie ma nowego systemu w odtwarzaczu. Pakiet pozostaje poniżej 4 MiB, liczba plików WebGL nie wzrasta.

## Dodatkowe głosy śledztwa i mieszkańców (26.12)
- Audyt statycznych wywołań dialogowych wykazał 98 kandydatów poza filmami; po dodatkowym sprawdzeniu mapy wbudowanych nagrań Resources stwierdzono, że 5 ma już nagrania, więc pominięto je. Z 93 rzeczywistych statycznych braków uzupełniono 21: Wiesiek, Michał, sąsiad, finał narratora, Zenek, zegar, Zdzisław oraz trzy pary rozmów mieszkańców. Łącznie 289 klipów; zachowano poprzednie 268, oba osobne filmy.
- W pakiecie pozostaje ograniczenie 4 MiB; przed dalszym uzupełnianiem 72 kandydatów należy bezpiecznie podzielić/ładować pakiety, bez rekompresji dotychczasowych nagrań.

- Rzeczywisty przegląd WebGL ujawnił zasłonięte pierwsze ujęcie garażu: blend próbował przesunąć kamerę z rozgrywki do odległej dekoracji i zatrzymywał ją na ścianie. Pierwsze ujęcie teraz od razu używa autorskiego kadru; przy przeszkodzie na trasie kolejnego ujęcia następuje cięcie zamiast blokady kamery. Płynne przejścia pozostają dla wolnej trasy. Wymaga ponownego obejrzenia rzeczywistych kadrów w WebGL.

## Marek i cywilne stroje mieszkańców (26.12)
- Dwa kompletne głosy Marka (AI Voice Generator, Deep) zastępują niepasującą mową urządzenia; 291 nagrań w archiwum. Pozostałe nienagrane kwestie piwnicy i domofonu pozostają jako czytelny tekst do odnowienia bezpłatnego limitu; żadnych nowych głosów Piper ani przeglądarkowych dla tych rozmów.
- Wiesiek i Staszek pozostają w ubraniach roboczych. Marek, Zenek, Mirek, Zdzisław i Waldek korzystają z pełnej teksturowanej siatki cywilnej o 12,5 tys. trójkątów na istniejącym rigu, bez torby i portretu Piotra. Indywidualne kolory odzieży i siwe włosy, zachowane detale atlasu, mipmapy i animacje.

## Ujęcia filmowe i Bombel (26.12)
- W czasie bezpłatnego limitu Bombel używa wyłącznie trzech istniejących, kompletnych głosów AI Voice Generator (Bombel Normal, Joanna Clear, Bombel Normal), z dopasowanymi kwestami i czasami. Oryginalne trzy nagrania Piper pozostają w archiwum, nie są odtwarzane w tej scence; oryginalny dialog można przywrócić po wygenerowaniu docelowych AI nagrań.
- Bezpieczny dobór alternatywnej pozycji kamery w scenach rozmów i spotkania Piotra, łagodna animacja dłoni przy chwytaniu i odkładaniu, unikanie rozległych gestów przy bliskiej postaci. W mieszkaniu torba i w garażu sok idą nad blatem po kontrolowanej trasie, Kluska zatrzymuje się przed miską. Scenografia: fazowane krawędzie na większych rekwizytach, jawnie dobrane materiały PBR z istniejącymi teksturami i normalnymi oraz kolizje kamery w izolowanym planie. Wymaga oglądu uruchomionych scen, nie oznacza pełnej fizyki wszystkich animacji.

## Wygładzanie bliskich ujęć, siatek i chwytu (26.12)
- Pomiar duplikatów położenia w GLB: Bombel 1135→661 grup ze skokiem normalnych >12°, Sąsiad 1383→724, Michał 356→256. U Michała 5 grup (34 wierzchołki) o niespójnych wagach tych samych kości ujednolicono; żadnych zmian animacji i liczby trójkątów. W Klusce dopasowano 20 par pewnych krótkich, zgodnych krawędzi; przesunięcie maks. 1.092 mm, bez nowych zdegenerowanych trójkątów. Próbę korekty siatki Asi wycofano, ponieważ naruszyła istniejącą kontrolę integralności oryginalnego ciała i płaszcza. Model Asi pozostaje identyczny bajtowo z #103. Pozostałe większe i niepewne otwory wymagają osobnego retopologizowania, nie przypadkowego wypełnienia. Zachowano wszystkie UV, kości, animacje i tekstury.
- W WebGL ujęcie soku pokazywało dłoń przechodzącą za blisko butelki, a twarze w domu i garażu były prześwietlone. Butelka po ujawnieniu stoi na blacie, dłoń dotyka boku na krótko; kadr szerszy, zachowany komediowy dialog. Ograniczono natężenie dodatkowych lamp i światła kierunkowego, zachowano ustawienia po filmie. Wymaga porównania rzeczywistego kadru.

## Bombel — nowa reżyseria, przegląd filmów (26.12)
- W rzeczywistych kadrach #103–104 kamera dialogu Bombla pokazywała obce postacie i napisy, zbyt bliski kadr i prześwietlenie. Zastąpiono go osobnym planem przy klatce, z trzema niezależnymi aktorami (Joanna, Bombel, Kluska), oświetleniem i sześcioma świadomie ustawionymi kadrami. Zachowano jednorazowe uruchomienie, pominięcie i normalny dialog bez automatycznego zaliczenia tropu.
- W realnych kadrach #104 trzy scenki świadków ujawniły to samo źródło przypadkowego kadrowania co Bombel. Wspólny plan rozmów ma osobne warianty piekarni, monitoringu i klatki sąsiada, rzeczywiste istniejące modele i stałą oś. Usunięcie/skip przywraca zwykłą rozmowę oraz jej stan.
- W finale domowym na ekranie pionowym szeroki plan pokazywał nadmiar pustego sufitu, a podpis teczki wykraczał poza jej obrys. Wprowadzono ujęcie mówiącego bohatera w kadrze pionowym, mniejszy podpis oraz szersze ujęcie Kluski. Spojrzenia na ludzi kierowane na wysokość twarzy, nie na korzeń modelu przy ziemi, także podczas ruchu. Nagrania scen odtwarzane bez automatycznego głosu urządzenia; tempo lektora uwzględnione także we śnie Kluski.
- Audyt archiwum: 113 spakowanych kwestii, 76 od AI Voice Generator i 37 wcześniejszych Piper TTS. Priorytet: 13 istniejących kwestii w pozostałych przerywnikach (garaż, trzy scenki świadków, kino) i sześć nowych kwestii Bombla/Asi. Plan tekstów i głosów w voice-batch105.json. **Etap roboczy: przed publikacją wymagane są rzeczywiste nagrania AI, pomiar długości, pełne CI i odtworzenie w WebGL.**
- Obsługa maksymalnie dwóch paczek głosów, bez zwiększania limitu 4 MiB na paczkę ani limitu plików wydania. Każda ma niezależny skrót, wersjonowane URL i rozłączne klucze. Nieudana druga paczka nie wyłącza nagrań z poprawnie wczytanej pierwszej. Przepakowanie bez nowych głosów zachowało wszystkie 291 kluczy i SHA dotychczasowych OGG oraz liczbę plików.
- Opcjonalna kontrola rzeczywistego artefaktu: scripts/smoke-adventure-films.mjs. LOBO_FILM_CASE wybiera bombel, shop, watch, neighbor, garage, cinema, mushroom, memory lub ending. LOBO_PUBLIC_DIR wskazuje katalog nadrzędny unity/, LOBO_CHROME_PATH i LOBO_PLAYWRIGHT_MODULE środowisko Chromium/Playwright. Przy finale 2/3 wybór opcji i wyjście z epilogu kalibruje się na prawdziwym zrzucie ekranu w LOBO_FILM_SHOTS; skrypt nie zgaduje współrzędnych. Zapis początkowy jest izolowany od prawdziwego gracza. Test wymaga rzeczywistych zdarzeń playback/ended każdej kwestii i zapisu po filmie; nie jest uruchamiany automatycznie przy każdej zmianie.

## Audyt mechanik, kolizji i rozdzielenia dialogów (#105, w przygotowaniu)
- Scena Bombla ma odrębną historię kolejki i wskazuje garaż Michała. Kod zamka pozostaje wyłącznie w dialogu śledztwa. Nowe ujęcia i sześć nagrań AI wymagają odsłuchu po odnowieniu bezpłatnego limitu.
- Przyczyna przenikania przez donicę na dziedzińcu: pomocnicza funkcja graficzna wyłączała collider nawet dla betonowych podstaw. Wybrane fizyczne elementy otrzymują jawne kolizje; liście, ozdoby i niebo pozostają niefizyczne. Obejmuje podstawy donic, pojazdy, kosze, ławki, słupy, wiatę (otwarte wejście), elementy placu zabaw. Lis sprawdza przeszkody na trasie. Do weryfikacji w WebGL: chodzenie do donicy, dookoła niej, ławki, samochody, wejścia, pies i NPC.
- Po zakończeniu osiedla gracz sam decyduje o wyjeździe do urzędu. Wznowienie nie przenosi automatycznie do finału; opcjonalne zadania i alternatywne zakończenie pozostają dostępne. Wzmocniono walidację ruchu dotykowego oraz pominięto zapisy identycznego stanu.
- Bombel: poszerzenie istniejącej skórkowanej siatki, bez zmiany animacji i indeksów. Do sprawdzenia wizualnego w scenie i podczas rozgrywki.
- Lokalnie 582 kontrole C# przeszły, podobnie dedykowane testy statyczne dotyczące nowych zmian. Nie oznacza to jeszcze kompilacji Unity, rzeczywistego testu WebGL ani publikacji.
- Reprodukcja rzeczywista #104: pobrano publiczny ZIP 6374cf7d, uruchomiono w Chromium (390×844, dotyk). Ta sama donica z fioletowym kwiatem była widoczna na zrzucie przed testem. Asia przy x=5.6000 przeszła od z=-39.6500 przez środek donicy z=-41.2724 aż do z=-46.1921. Potwierdzone fizyczne przenikanie, bez błędów pageerror. Regresja `LOBO_FILM_CASE=collision`: baseline `LOBO_COLLISION_BASELINE=1`; na nowym buildzie oczekuje zatrzymania przed donicą i drożnego obejścia, nie samego braku ruchu.

## Integracja PR #105–107 z pakietem filmów i kolizji
- Scalenie robocze z #107 (zawiera #105–106) zachowuje poprawki wydajności, paneli, dziennika, stroje i potwierdzanie odpowiedzi, równolegle z korektami kolizji, przebiegu finału i filmów. Konflikt zapisu rozwiązano na korzyść lokalnego cache JSON, w HUD zachowano zarówno przycisk URZĄD, jak i COFNIJ.
- Lokalne profile mowy urządzenia nie mogą zastępować nagrań w Adventure 3D. Adventure odtwarza dostępne przygotowane klipy bez zmiany tempa przez profil lektora, a brak nagrania pozostawia tekst. Tryby poza Adventure zachowują poprzednie zachowanie. Nowe klipy wyłącznie AI Voice Generator.
- Przed publikacją wymagana pełna kompilacja, test rzeczywistego dialogu wybierz/cofnij/zatwierdź i pozostałe wcześniej zaplanowane testy.
- CI #107 wykazało rzeczywisty CS0165 (confirm, undo, LoboAdventureEstate.cs:805). Zainicjalizowano oba przechwytywane przez callback przyciski przed rejestracją funkcji. Testy Core/Quality #107 przeszły, kompilacja Unity nie; wymaga nowej kompilacji pakietu po poprawce.
- #107 uaktualnione do 4600ce7: dodano cztery sekrety uliczne, reakcje po Ostatnim kursie, adaptację joysticka/HUD i nową geometrię kamery. Własne poprawki kolizji zachowane; konflikt przycisków rozstrzygnięty bez powielania naprawy CS0165. Sprawdzenia wymagają kamera w ciasnych miejscach, wchodzenie/wychodzenie z dialogów, zapis nowych sekretów i przycisk URZĄD.
- Po drugim połączeniu: 622 kontrole domenowe C# zakończone sukcesem; sześć ukierunkowanych testów Node (kolizje, film, zapis/przejście do finału, polityka nagrań, profil odtwarzacza) zaliczonych. To nie jest jeszcze pełna kompilacja Unity ani odtworzenie nowego WebGL.

## Cofnięcie głosów systemowych z #107 (decyzja Piotra 21:14)
- Usunięto w całości nowe profile mieszkańców, sloty głosów i zmianę wysokości/tempa lektora. Przywrócono dawną sygnaturę C#/WebGL i odtwarzacz z obsługą dwóch paczek nagrań. Nie zmieniono istniejących plików OGG i indeksów. Adventure nie odtwarza mowy systemowej w miejsce brakującej kwestii; tekst jest czytelny, nowe nagrania tylko AI Voice Generator. Inne tryby zachowują dawną funkcję głosu urządzenia.
- Zachowano wszystkie pozostałe poprawki #107, w tym weryfikację wyboru, cofanie, kamerę, sekrety, progres i stroje.

## Integracja PR #108 z pakietem filmów i kolizji
- Zachowano Ranczo Rafała, cztery zagrody, osiem zwierząt, poszlaki z udziałem psa, dwa zakończenia i nowy przerywnik. Scalono jego ścieżkę czasu/obsługę filmu z nowymi scenami Bombla i świadków (bez zastępowania). Nowy film wymaga pięciu prawdziwych nagrań AI; jego tempo będzie wyliczone z długości klipów. Nie przywrócono profili głosów systemowych, również dla Rafała.
- Potwierdzić budżet WebGL, przejście z parku do rancza, zapis/wznowienie, wszystkie cztery zagrody, Kluskę przy królikach i oba rozstrzygnięcia przed publikacją.
- #108 WebGL run 52003418069: Unity skompilował kod, ale dane 31 689 222 B przekroczyły limit 31 457 280 B o 231 942 B. W raporcie obraz ładowania 512,1 KiB był ładowany drugi raz do Unity Resources, mimo że jedyny używany wariant to zewnętrzne cover.jpg. Przeniesiono oryginalny JPG i meta do ArtSource bez zmiany bajtów, poprawiono kopiowanie do artefaktu; dostępne tematy UI pozostają bez zmian. Nie zwiększono limitu. Dodatkowo build potwierdza wszystkie siedem części każdego zwierzęcia (glTFast logował błędy importu mimo obecności prefabów). Konieczny nowy build i realna kontrola modeli.
### Kadry i mimika
- Dziesięć portretów z osobnymi kształtami powiek i ust. Ruch ust na podstawie czasu wypowiedzi, bez analizy fonemów. Walidacja importu w Unity.
- Spojrzenia na głowę rozmówcy, gesty odpowiedzi, cięcia między kontrplanami, korekta kadru pod napisy, rekwizyty garażu i ujęcie rancza. Film po Nowej grze bez zmian.
- Próbna paczka rancza przekroczyła 30 MiB. Kompresja Crunch teł WebGL bez zmiany limitu. Sprawdzić wynik CI i zbliżenia na urządzeniu.

## Integracja PR #109 — mimika i filmowe detale
- Włączono nowe morfy oczu/ust i dyskretne gesty, dodatkowe ujęcia i rekwizyty garażu, zachowując istniejące autorskie sceny Bombla i świadków (bez zastąpienia ich dawnym wspólnym kodem). Jeden wygładzany system spojrzeń, respektuje jawne przesunięcie na wysokość twarzy. Przy błędnie zaimportowanym detalu twarzy jest bezpieczne usunięcie samego detalu, bez usunięcia modelu. Ranczo pozostaje oparte na faktycznej długości AI nagrań.
- Kompresja Crunch wyłącznie nieprzezroczystych teł menu WebGL; bez zmiany rozdzielczości, atlasów modeli ani głosów. Osobno pozostaje bezstratne przeniesienie obrazu ładowania do ArtSource. Wymaga kontroli rozmiaru, jakości menu oraz wizualnej kontroli oczu/ust i klipów w WebGL.
### Sąsiedzi i bohaterowie
- Płaszcz Asi i plik Joanna.glb bez zmian. Nowy szal na stawie Spine02, łańcuszek Piotra i detale pyska Kluski w CastDetails.glb. Modele dopasowane stylistycznie, bez importowania fotografii do gry. Kluska i Piotr zachowują wagi, klipy i szkielet. Narzędzia w Unity/Tools/Art.
- Nowe wymiany zdań i pokazywanie telefonu, chleba lub listu dłonią z IK. Skrzynki przy klatce 4, awizo zależne od obecności Haliny i etapu sprawy. Biblioteczka na wschodnim skraju parku, wariant z Kluską. Bez nowych pól zapisu.
- Sprawdzono geometrię w pozie bazowej w Blenderze, lokalnie 618 testów domeny i 58 testów Node oraz kontrola struktury. Wymagają oględzin w ruchu połączenia dłoni i rekwizytów oraz szal podczas biegu.

## Korekta mimiki — import glTFast 6.20
- W publicznym #110 oraz artefakcie #112 odtworzono wystające fragmenty ust (m.in. Piotr w garażu). Oficjalny pakiet glTFast 6.20.0 `MorphTargetsGenerator.AddToMesh` zapisuje pełną klatkę z wagą 1f; wcześniejszy kod zakładał 100/92 i ekstrapolował aż 100-krotnie. Zamiast maskowania błędu odczytujemy rzeczywistą wagę klatki i mnożymy ją przez ograniczone 0..1 sterowanie na każdym rendererze; usta mają delikatniejszy zakres 0..0.72. Weryfikacja importu sprawdza każdą wagę. Oryginalne modele i nagrania bez zmian. Wymaga porównania klatek Pani Bułeczki, Bombla i Piotra w realnym WebGL.

## Dopracowanie modeli, ruchu i faktur mieszkańców
- W WebGL zaobserwowano przenikanie dłoni Bombla przez poszerzone biodra. W Blenderze 4.3.2 policzono pary przecinających się trójkątów skóry i ubrania/spodni w pięciu klatkach Idle (2622 łącznie) i pięciu Walk (1189). Dopasowana siatka ogranicza tylko nadmiar bocznej szerokości przy biodrach, zachowuje okrągły brzuch; dodatkowo kontrolowany ruch nisko opuszczonych ramion do 10° poza ciałem przywraca pozę przed każdą ewaluacją, nie ingeruje w IK/rekwizyty. Symulacja w Blenderze tego samego wzoru: 17 par Idle i 138 Walk, nie jest to dowód usunięcia wszystkich kolizji in-game. Oryginalne kości, klipy, indeksy, UV, wagi, pozostałe pozycje i istniejące obrazy zweryfikowane bajtowo.
- Bombel, Michał, Sąsiad i Rafał mieli metaliczność skóry/ubrań .4 i nadmierny połysk. Poprawiono właściwości materiałów, dodano niewielką bezszwową fakturę tkaniny i subtelną mapę normalną na ubraniach; zachowano oryginalną kolorystykę i tatuaż Rafała. Pozostałe źródłowe modele nietknięte. GLB około 4 KB dodatkowych danych na model.
- Duże płaskie chodniki i powierzchnie terenu korzystają z tekstur odniesionych do rozmiaru geometrii (powtarzanie co ~2 m), albedo oraz normal, bez nowych materiałów, renderów i colliderów. Wymaga oględzin i pomiarów WebGL w tej samej rozdzielczości; bez deklarowania poprawy FPS.

- W rzeczywistym WebGL poprzednia poprawa materiału nie usunęła białych ramion Rafała. Oryginalny 512×256 atlas tatuaży istnieje wewnątrz GLB; przypisano dokładnie te same bajty przez zasób Unity do standardowego materiału tylko na slocie Rafal_Ink. Weryfikacja: wczytanie zasobu 512×256 i równość bajtów, następnie nowy kadr WebGL (nie deklarować poprawy atlasu przed obejrzeniem obrazu).

## Przegląd Adventure po #119
- Wspólny podział kadru i menu, krótszy nagłówek na małych ekranach, wskaźnik latarki, zamykanie torby klawiszem I. Przewijane podsumowania wszystkich zakończeń. W radiu trzy impulsy używają tej samej tolerancji co zatwierdzanie, błędy są widoczne w panelu.
- Atlas i cel piwnicy Ikara 15 korzystają z granic zapisu. Nawigacja rozróżnia wschodnie odnogi. Kamera rozmowy obraca się ku rozmówcy, kadr filmowy łagodniej reaguje na drugi wiersz napisów.
- Przycisk Kluski reaguje na dystans i przeszkody. Ukłon i gest ręki z IK, synchronizacja nóg zwierząt na ranczu z przebytą drogą, lot i powrót gołębi. Bez zmiany zapisów, płaszcza, plików głosów ani filmu startowego.
- Kontrole lokalne: 690 testów domeny, 91 Node i struktura projektu. Pozostaje ocena kontaktu ręki z psem na nierównym terenie i kadru w skrajnych proporcjach na urządzeniu.

### Krypta 13 — Tajne posiedzenie pod Gądowem
- Oddzielna przygoda z wezwaniem przy wiacie 000, trzema świadkami rozłożonymi na Ikara, park i plac przed kościołem, domofonem przy wschodnim murze za kinem, trzema nawami schronu i zagadką centrali. Dawne puszki z piwnicy to jedynie podsłuch, a stare odkrycie mandatu pozostaje w zapisach.
- Dwa nowe animowane przerywniki, zachowany finał posiedzenia, 14 nowych autentycznych nagrań AI Voice Generator (474 nagrania łącznie). Dwa rozłączne rozstrzygnięcia i fizyczne pamiątki; księga, obwody, zeznania oraz stan torby z jednej logiki. Brak zmian w filmie Nowej Gry i zwiastunie.
- Nowe pola zapisu są addytywne; 24 zadania poboczne, 28 sekretów i 11 głównych tropów. Cthulhu pozostaje niezależną misją na Ikara 15.
- Weryfikacja rzeczywistego WebGL wykazała nakładanie się Leokadii z Bomblem (odstęp 0,2 m); przeniesiono świadka na otwarty chodnik za wiatą. Poprawiono też kierunki czytelnych oznaczeń centrali, stół posiedzeń do ludzkiej wysokości, statycznych uczestników oraz oświetlenie i kompozycję dwóch nowych przerywników. Głosy nie zmienione.
- Pakiet jakościowy schronu: siedem oryginalnych modeli Blender (grodź z kołem, domofon z grillem, centrala z miernikami, przekaźnik, otwarty regał segregatorów, stół i telefon obrotowy), 14 552 trójkąty, GLB 617 336 B. Nowe powtarzalne tekstury betonu i posadzki 1024², mipmapy/anizotropia, używane też w filmach. Zachowano pierwotne bryły kolizyjne; wizualny regał nie zasłania akt, grodź widocznie przesuwa się w bok na szynie, statyczne zasoby grupowane po materiale (bez błędu nieczytelnej siatki). Zweryfikowany eksport, wymiary, kompletność materiałów. Ponowne testy konkretnego gracza WebGL poprzedzą wdrożenie.

### Żyjące osiedle — pakiet po Krypcie 13 (w trakcie weryfikacji)

- Wędrujący mieszkańcy nie zatrzymują się automatycznie w szerokim promieniu Asi. Ustępują na rzeczywistym torze kolizyjnym, próbują bocznego obejścia, naturalnie witają bohaterkę i wykonują różnorodne odpoczynki na istniejących trasach.
- Mieszkańcy reagują na siebie krótkimi gestami także bez dialogu; nie przerywają zadań, scen filmowych, walki ani rozmowy. Rozmowa dwóch postaci jest możliwa tylko przy gotowych obu nagraniach i widoczności.
- Pięć nowych par rozmów, dziesięć nagrań AI Voice Generator; 484 unikalne nagrania z zachowaniem 474 poprzednich. Bez systemowego TTS i nowych zakupów.
- Pięć nowych modeli akcesoriów, zróżnicowane materiały cywilnych ubrań; zachowane szkielety, animacje i kolizje postaci.
- Testy lokalne 132/132, struktura OK; pozostały pełny build i fizyczna weryfikacja ruchu, rozmów oraz dopasowania akcesoriów w WebGL. Oryginał filmu „Nowa gra”, zwiastun i zapis rozgrywki bez zmian.
