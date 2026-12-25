# LOBO Adventure 3D — stan, decyzje i priorytety

Aktualizacja: 25.12.2026, 15:30 CET.

## Wersja publiczna (potwierdzona)
- Commit `872cec7f576c4eda43294fdacfaf4b677d44ae51`, Cloudflare: [Przygoda 3D](https://lobo-preview.xelnarek.workers.dev/unity/index.html?mode=adventure).
- WebGL, core, quality i Cloudflare workflow: sukces. Chromium rzeczywiście załadował grę, sprawdził intro, obie riggowane postacie, ruch, powrót do selektora oraz Android touch i obrót. Nie jest to pomiar wydajności na fizycznych urządzeniach.
- Zweryfikowano publiczne siedem zasobów SHA-256, health API, ZIP (CRC i manifest). [ZIP](https://github.com/xelnarek/Lobo-gam-/releases/download/unity-webgl-872cec7f576c4eda43294fdacfaf4b677d44ae51/LOBO-Unity-WebGL.zip).
- Publiczne elementy: intro wideo, osiedle z wielkiej płyty, Biedronka, plac zabaw, tropy, teściowa, Kurier Zenek, dual joystick, poprawiony mobilny nagłówek, niezależne zapisy. Pierwszy rozdział nie jest jeszcze pełną kampanią.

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
