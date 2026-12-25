import type { FallbackCaseBlueprint } from './fallback-extras';
import type { ActionScene } from '@/src/types/game';

// Fictional bureaucratic noir. All testimony, clue IDs and answers refer to this case only.
const cause = 'Ukrycie nieprawdziwych wyników kwartalnych przed komisją kontrolną';
const method = 'Odłożenie podpisanego raportu do pudła dokumentów odrzuconych';
const suspect = 'npc-roman';
const caseId = 'case-biuro-04';
const scene = (id: string,title: string,narration: string, a: [string,string],b: [string,string],c: [string,string]): ActionScene => ({
  id,title,narration,choices:[
    { id:'A',label:a[0],consequence:a[1],nervesDelta:0,tensionDelta:7,suspicionDelta:0,scoreDelta:95 },
    { id:'B',label:b[0],consequence:b[1],nervesDelta:4,tensionDelta:10,suspicionDelta:5,scoreDelta:75 },
    { id:'C',label:c[0],consequence:c[1],nervesDelta:20,tensionDelta:24,suspicionDelta:25,scoreDelta:22 },
  ],
});

export const FALLBACK_CASES_SATIRE: FallbackCaseBlueprint[] = [{
  id:caseId,
  theme:'biuro',
  title:'Komisja do spraw komisji',
  themeKey:'biuro_komisja',
  settingLabel:'Fikcyjny Urząd Doskonałości, noc przed kontrolą',
  spark:'Podpisany raport zniknął z sali obrad tuż przed kontrolą. Został tylko dyplom „najbardziej przejrzystej organizacji roku”.',
  narration:'Kawa stygnie, kserokopiarka sapie jak świadek koronny, a tablica wyników pokazuje sto procent sukcesu. Liczba sukcesów jest jedyną rubryką pozbawioną przypisów.',
  plan:{
    culpritId:suspect,culpritRef:suspect,culpritName:'Roman Rylski',
    crimeMethod:method,motive:cause,
    physicalConstraint:'Ostatni oryginał raportu był w zamkniętej sali; dostęp mieli wyłącznie członkowie komisji.',
    timeline:[
      '01:45 — Mira podpisuje oryginalny raport i pozostawia go na stole komisji.',
      '01:58 — Roman odbiera z sekretariatu wyniki kontroli wewnętrznej.',
      '02:17 — Rejestr wskazuje obecność Romana w sali obrad; pudło odrzuconych dokumentów trafia do archiwum.',
      '02:24 — W archiwum numer plomby pudła zgadza się z protokołem przyjęcia.',
      '02:31 — Mira zgłasza brak oryginału, a archiwista odkłada pudło do sprawdzenia.',
    ],
    contradiction:'Roman twierdzi, że nie był w sali po drugiej, lecz rejestr wejść odnotował jego imienną kartę o 02:17 i potwierdzony odbiór pudła.',
    lieMatrix:[
      {npcId:suspect,claim:'Po drugiej nie wchodziłem do sali komisji.',evidenceId:'ev-biu4-1',contradictionReason:'Rejestr wejść i podpis przy odbiorze sali wskazują Romana o 02:17.'},
      {npcId:suspect,claim:'Nie odbierałem wyników kontroli wewnętrznej.',evidenceId:'ev-biu4-2',contradictionReason:'Podpis Romana jest na karcie odbioru wyników o 01:58, wraz z adnotacją o rozbieżności.'},
    ],
    redHerring:{suspectId:'npc-ela',evidenceId:'ev-biu4-3',looksLike:'Na formularzu odbioru pudła widnieje nazwisko Eli.',rebuttalEvidenceId:'ev-biu4-4',rebuttal:'Karta dyżuru wyklucza Elę z sali; formularz opisuje jej późniejsze przyjęcie przesyłki do archiwum.'},
    falseLeadRef:'npc-ela',
    rebuttal:'Ela przyjęła pudło dopiero w archiwum; nie miała dostępu do sali w chwili zaginięcia dokumentu.',
    npcSecrets:[
      {npcId:'npc-ela',secret:'Ma prywatny ranking najgorszych formularzy urzędu. Na pierwszym miejscu jest wniosek o wniosek.'},
      {npcId:'npc-mira',secret:'Dopisała do raportu uwagę, że wskaźnik zaufania mierzono wyłącznie wśród kierownictwa.'},
      {npcId:'npc-jan',secret:'Zamienił na tablicy hasło „zero błędów” na „zero zgłoszeń błędów”.'},
    ],
  },
  suspects:[
    {id:suspect,name:'Roman Rylski',role:'Dyrektor optymalizacji sukcesu',alibi:'Po drugiej nie wchodziłem do sali komisji.',motive:'Obawia się ujawnienia rozbieżności wyników.',testimony:'Nie odbierałem wyników kontroli wewnętrznej.',trait:'Nazywa porażkę etapem przejściowym',accessory:'tie',avatarShape:'square',color:'#b98542'},
    {id:'npc-mira',name:'Mira Zielna',role:'Analityczka',alibi:'Podpisałam raport o 01:45 i zostałam przy recepcji.',motive:'Chce, żeby liczby wreszcie się zgadzały.',testimony:'Oryginał raportu zostawiłam w sali, nie w archiwum.',trait:'Liczy nawet przerwy na kawę',accessory:'glasses',avatarShape:'round',color:'#278781'},
    {id:'npc-ela',name:'Ela Rudna',role:'Archiwistka',alibi:'Od drugiej dyżurowałam w archiwum, a nie w sali.',motive:'Nie chce kolejnego audytu papierów.',testimony:'Przyjęłam zaplombowane pudło o 02:24.',trait:'Ma porządek w chaosie',accessory:'collar',avatarShape:'diamond',color:'#997346'},
    {id:'npc-jan',name:'Jan Północny',role:'Technik i woźny',alibi:'Sprawdzałem oświetlenie w recepcji przed kontrolą.',motive:'Chce uniknąć nocnej nadgodziny.',testimony:'Po drugiej ktoś przechodził z pudłem w stronę archiwum.',trait:'Nazywa kserokopiarkę szefową',accessory:'hood',avatarShape:'hex',color:'#705d95'},
  ],
  evidence:[
    {id:'ev-biu4-1',title:'Imienny rejestr sali',category:'raport',description:'Rejestr i podpis porządkowy potwierdzają wejście Romana do sali komisji o 02:17 oraz odbiór pudła.',foundAt:'Wejście do sali obrad',isRevealed:true,unlockRound:1},
    {id:'ev-biu4-2',title:'Karta kontroli wewnętrznej',category:'notatka',description:'Podpis Romana o 01:58 potwierdza odebranie raportu z rozbieżnościami kwartalnymi.',foundAt:'Sekretariat',isRevealed:false,unlockRound:1},
    {id:'ev-biu4-3',title:'Formularz odbioru pudła',category:'raport',description:'Ela figuruje jako odbiorczyni przesyłki w archiwum o 02:24, bez wskazania zawartości.',foundAt:'Rejestr archiwum',isRevealed:false,unlockRound:1},
    {id:'ev-biu4-4',title:'Karta dyżuru archiwistki',category:'notatka',description:'Wartości godzinowe oraz podpis zmiany potwierdzają obecność Eli w archiwum od 02:00.',foundAt:'Biurko archiwistki',isRevealed:false,unlockRound:2},
    {id:'ev-biu4-5',title:'Oryginał w pudle odrzuconych',category:'koperta',description:'Archiwista otworzył pudło z numerem zgodnym z protokołem. Wewnątrz znajduje się podpisany raport Miry.',foundAt:'Strefa zwrotów archiwum',isRevealed:false,unlockRound:2},
  ],
  motiveOptions:[cause,'Zniszczenie planu zmian woźnego','Ukrycie prywatnej listy formularzy Eli','Zemsta analityczki za zimną kawę'],
  methodOptions:[method,'Przypadkowe zostawienie raportu w recepcji','Przeniesienie raportu do gabloty dyplomów','Zniszczenie oryginału w kserokopiarce'],
  truthSummary:'Roman chciał odwlec ujawnienie rozbieżności kwartalnych. Po odebraniu wyników kontroli wszedł do sali i odłożył oryginał do pudła odrzuconych dokumentów. Rejestry i odnaleziony podpisany raport rozstrzygają sprawę.',
  coopClues:{packA:'Roman odebrał wyniki z rozbieżnościami i wszedł do sali o 02:17.',packB:'Ela przyjęła pudło dopiero później, a podpisany oryginał znaleziono w jego wnętrzu.'},
  actionScenes:[
    scene('biu4-s1','Alarm na trzecim piętrze','Telefon centrali dzwoni, zanim ekspres zdąży wydać parę. Komisja właśnie powołała komisję śledczą.',
      ['Zabezpiecz rejestr wejść','Numer karty i podpis dają konkretny punkt na osi czasu.'],['Sprawdź salę obrad','Potwierdzasz miejsce, w którym ostatnio widziano raport.'],['Zwołaj zebranie wszystkich komisji','Po kwadransie powstaje agenda zebrania o agendzie. Czas przepada.']),
    scene('biu4-s2','Wskaźnik sukcesu','Roman chowa terminarz, kiedy widzi kartę kontroli. Na ścianie wisi wykres o niezwykłej zgodności z marzeniami.',
      ['Zestaw kartę odbioru z rejestrem','Kolejność faktów ujawnia możliwy motyw.'],['Zapytaj Mirę o podpis','Potwierdzasz ostatnie pewne miejsce oryginału.'],['Oskarż Romana bez dowodu','Rozmówca odsyła cię do rzecznika od wizerunku. Przykrywka słabnie.']),
    scene('biu4-s3','Archiwum cudów','Ela trzyma protokół odbioru. Na pudełkach są etykiety, których ważność wygasła przed wynalezieniem etykiet.',
      ['Porównaj godziny odbioru i dyżuru Eli','Oddzielasz osobę przyjmującą przesyłkę od chwili jej wysłania.'],['Zabezpiecz formularz odbioru','Dokument zachowujesz do późniejszego porównania.'],['Uznaj nazwisko na formularzu za winę','Fałszywy trop zabiera czas i zamyka rozmowę.']),
    scene('biu4-s4','Niepokój na korytarzu','Jan próbuje uspokoić kontrolerów. Kserokopiarka drukuje kartkę z napisem BŁĄD, jedyną uczciwą deklarację dnia.',
      ['Zestaw zeznanie Jana z osią czasu','Ustalasz kierunek przemieszczania pudła bez zgadywania.'],['Poproś Jana o potwierdzenie podpisów','Zbierasz dodatkowy kontekst, zachowując spokój.'],['Przerwij kontrolę teatralnym przemówieniem','Wzrasta napięcie; kontrolerzy chcą dodatkowych protokołów.']),
    scene('biu4-s5','Pudełko odrzuconych','Archiwista przynosi zaplombowane pudło do stanowiska badań. W środku czeka coś więcej niż procedura.',
      ['Sprawdź numer i udokumentuj oryginał','Odnaleziony raport potwierdza los dokumentu.'],['Wezwij niezależnego archiwistę','Zyskujesz świadka przy sprawdzaniu zawartości.'],['Zlekceważ zgodność numerów','Tracisz wiarygodność; kolejne wyjaśnienia zabiorą czas.']),
    scene('biu4-s6','Cisza przed werdyktem','Kontrola wchodzi do sali. Dyplom przejrzystości spada ze ściany, ale nikt nie chce złożyć do niego zawiadomienia.',
      ['Przedstaw raport, rejestr i motyw','Spójna sekwencja dowodów domyka sprawę.'],['Wyjaśnij dlaczego formularz Eli nie przesądza winy','Oczyszczasz fałszywy trop i ograniczasz błędne wnioski.'],['Wygłoś werdykt tylko na podstawie dyplomu','Dokument o sukcesie nie jest dowodem; raport traci wartość.']),
  ],
  interrogationRounds:[
    {round:1,evidenceHint:'Rejestr sali: Roman o 02:17.',statements:['Roman nie wchodził do sali po drugiej.','Mira podpisała oryginał przed drugą.','Raport zniknął z komisji.','Ela dyżurowała w archiwum.'],lieIndex:0,explanation:'Imienny zapis o 02:17 przeczy alibi Romana.'},
    {round:2,evidenceHint:'Karta odbioru: podpis Romana o 01:58.',statements:['Kontrola była zaplanowana.','Roman nie odebrał wyników kontroli.','Wyniki zawierały rozbieżności.','Mira podpisała raport.'],lieIndex:1,explanation:'Karta kontroli zawiera podpis odbiorcy: Romana.'},
    {round:3,evidenceHint:'Formularz podaje 02:24 jako chwilę przyjęcia pudła w archiwum.',statements:['Ela przyjęła pudło w archiwum.','Formularz dotyczy odbioru.','Ela odebrała pudło w sali o 02:17.','Przyjęcie nastąpiło po drugiej.'],lieIndex:2,explanation:'Odbiór w archiwum o 02:24 to nie obecność w sali o 02:17.'},
    {round:4,evidenceHint:'Karta dyżuru potwierdza obecność Eli w archiwum od 02:00.',statements:['Ela pełniła dyżur w archiwum.','Na karcie widnieje podpis zmiany.','Komisja obradowała w innej sali.','Ela przez cały czas była w sali komisji.'],lieIndex:3,explanation:'Karta dyżuru wyklucza taką wersję.'},
    {round:5,evidenceHint:'W pudle odrzuconych znaleziono podpisany oryginał raportu.',statements:['Oryginał został zniszczony w kserokopiarce.','Pudło zostało zbadane w archiwum.','Numer pudełka zgadzał się z protokołem.','Podpisany raport istniał.'],lieIndex:0,explanation:'Odnaleziony oryginał obala hipotezę o jego zniszczeniu.'},
  ],
  duelQuestions:[
    {id:'dq-biu4-1',question:'O której rejestr wskazał Romana w sali?',options:['01:45','01:58','02:17','02:31'],correctIndex:2},
    {id:'dq-biu4-2',question:'Co wykluczyło Elę z sali?',options:['Dyplom','Karta dyżuru','Kawa','Wykres'],correctIndex:1},
    {id:'dq-biu4-3',question:'Gdzie znaleziono oryginał?',options:['W recepcji','W gablocie','W pudle odrzuconych','W drukarce'],correctIndex:2},
  ],
}];
