import {
  SCHEMA_VERSION,
  type GameSettings,
  type PassPlayActiveState,
  type ThemeSlug,
  type TwistBeat,
} from '@/src/types/game';
import { FALLBACK_CASES_A } from './fallback-cases-a';
import { FALLBACK_CASES_B } from './fallback-cases-b';
import { FALLBACK_CASES_C } from './fallback-cases-c';
import { FALLBACK_CASES_EXTRA } from './fallback-cases-extra';
import {
  FALLBACK_TWISTS,
  FORBIDDEN_WORD_POOL,
  ITEM_POOL,
  PENALTIES_18_PLUS,
  PENALTIES_FUNNY,
  type FallbackCaseBlueprint,
} from './fallback-extras';

const CASES: FallbackCaseBlueprint[] = [
  ...FALLBACK_CASES_A,
  ...FALLBACK_CASES_B,
  ...FALLBACK_CASES_C,
  ...FALLBACK_CASES_EXTRA,
];

function pickCase(theme: ThemeSlug, seed: number): FallbackCaseBlueprint {
  const matching = CASES.filter((item) => item.theme === theme);
  const pool = matching.length > 0 ? matching : CASES;
  return pool[Math.abs(seed) % pool.length];
}

function pickLocalPenalty(settings: GameSettings, seed: number): string {
  if (!settings.penaltiesEnabled) return 'Brak kary — gracie wyłącznie o honor.';
  const pool = settings.humor === '18+' || settings.intensity >= 4 ? PENALTIES_18_PLUS : PENALTIES_FUNNY;
  return pool[Math.abs(seed) % pool.length];
}

function pickLocalTwists(count: number, seed: number): TwistBeat[] {
  const pool = FALLBACK_TWISTS.filter((t) => t.tag === 'all' || t.tag === '3+');
  const source = pool.length >= count ? pool : FALLBACK_TWISTS;
  return Array.from({ length: count }, (_, i) => {
    const item = source[(Math.abs(seed) + i) % source.length];
    return {
      round: Math.min(5, i + 1),
      archetype: item.archetype,
      headline: item.headline,
      narration: item.narration,
      detail: item.detail,
      stamp: item.stamp,
      hotSeatQuestion: item.hotSeatQuestion,
      leakHint: item.leakHint,
      tensionDelta: item.tensionDelta,
      timePenaltySeconds: item.timePenaltySeconds,
    };
  });
}

function makeClientGameId(seed: number): string {
  if (typeof globalThis !== 'undefined' && globalThis.crypto && 'randomUUID' in globalThis.crypto) {
    return globalThis.crypto.randomUUID();
  }
  return `pp-${seed}-${Math.floor(Math.random() * 1_000_000)}`;
}

export function buildPassPlaySession(
  settings: GameSettings,
  nicks: string[],
  seed: number = Math.floor(Date.now() / 1000)
): PassPlayActiveState {
  const cleanNicks = [...new Set(nicks.map((nick) => nick.trim()).filter(Boolean).map((nick) => nick.slice(0, 18)))].slice(0, 8);
  if (cleanNicks.length < 3) {
    throw new Error('Pass & Play wymaga co najmniej trzech różnych graczy.');
  }

  const safeSeed = Number.isFinite(seed) ? Math.abs(Math.trunc(seed)) : Math.floor(Date.now() / 1000);
  const bp = pickCase(settings.theme, safeSeed);
  const culpritIdx = safeSeed % cleanNicks.length;
  const culpritId = `pp-${culpritIdx}`;
  const culpritName = cleanNicks[culpritIdx];
  const originalCulpritName = bp.plan.culpritName;
  const retarget = (text: string) =>
    originalCulpritName ? text.split(originalCulpritName).join(culpritName) : text;

  const witnessSuspects = bp.suspects.filter((suspect) => suspect.id !== bp.plan.culpritId);
  const availableSuspects = witnessSuspects.length > 0 ? witnessSuspects : bp.suspects;
  const witnessObjectives = [
    'Ułóż oś czasu. Pilnuj minut, miejsc i tego, kto miał dostęp.',
    'Sprawdź, czyja wersja nie zgadza się z konkretnym dowodem.',
    'Broń wiarygodnego świadka, ale nie ukrywaj faktów, które go obciążają.',
    'Oddziel prawdziwy motyw od prywatnego wstydu i pobocznych długów.',
    'Zwracaj uwagę na szczegóły. Jedna godzina może obalić całe alibi.',
    'Zadawaj krótkie pytania. Nie zdradzaj od razu całej swojej karty.',
    'Sprawdź fałszywy trop i znajdź dowód, który go obala.',
  ];

  const publicEvidence = bp.evidence.map((item) => ({
    id: item.id,
    title: item.title,
    description: retarget(item.description),
    foundAt: item.foundAt,
    unlockRound: item.unlockRound,
  }));
  const revealedEvidenceIds = bp.evidence
    .filter((item) => item.isRevealed && !item.burned)
    .map((item) => item.id);

  return {
    schemaVersion: SCHEMA_VERSION,
    gameId: makeClientGameId(safeSeed),
    settings,
    caseTitle: bp.title,
    settingLabel: bp.settingLabel,
    spark: retarget(bp.spark),
    narration: retarget(bp.narration),
    culpritId,
    culpritName,
    motive: retarget(bp.plan.motive),
    method: retarget(bp.plan.crimeMethod),
    truthSummary: retarget(bp.truthSummary),
    contradiction: retarget(bp.plan.contradiction),
    falseLeadReveal: retarget(bp.plan.redHerring?.rebuttal || bp.plan.rebuttal),
    timeline: bp.plan.timeline.map(retarget),
    publicEvidence,
    revealedEvidenceIds,
    penaltySuggestion: pickLocalPenalty(settings, safeSeed),
    twists: pickLocalTwists(3, safeSeed),
    activeTwistIndex: -1,
    stage: 'deal',
    players: cleanNicks.map((nick, idx) => {
      const isCulprit = idx === culpritIdx;
      const witnessIndex = idx < culpritIdx ? idx : idx - 1;
      const suspect = availableSuspects[Math.max(0, witnessIndex) % availableSuspects.length];
      const privateSecret = suspect
        ? bp.plan.npcSecrets.find((item) => item.npcId === suspect.id)?.secret
        : undefined;
      const evidence = bp.evidence.length > 0
        ? bp.evidence[(safeSeed + Math.max(0, witnessIndex)) % bp.evidence.length]
        : undefined;
      const contradiction = suspect
        ? bp.plan.lieMatrix.find((item) => item.npcId === suspect.id)
        : undefined;
      const contradictionEvidence = contradiction
        ? bp.evidence.find((item) => item.id === contradiction.evidenceId)
        : undefined;
      const witnessPack = (Math.max(0, witnessIndex) + safeSeed) % 2 === 0
        ? bp.coopClues.packA
        : bp.coopClues.packB;

      const culpritBrief = [
        `To Ty jesteś sabotażystą przy sprawie „${bp.title}”.`,
        `Prawdziwa metoda: ${retarget(bp.plan.crimeMethod)}.`,
        `Prawdziwy motyw: ${retarget(bp.plan.motive)}.`,
        `Wiesz, co wydarzyło się naprawdę: ${retarget(bp.truthSummary)}.`,
        'Broń swojej wersji, podważaj cudze godziny i kieruj rozmowę na wiarygodny fałszywy trop.',
        'Nie wymyślaj nowej metody. Trzymaj się faktów z karty, bo sprzeczności Cię zdradzą.',
      ].join(' ');

      const witnessBrief = [
        suspect ? `Postać: ${suspect.name}, ${suspect.role}.` : 'Postać: świadek sprawy.',
        suspect ? `Twoje oficjalne alibi: ${retarget(suspect.alibi)}` : '',
        suspect ? `Twoje zeznanie: ${retarget(suspect.testimony)}` : '',
        privateSecret ? `Prywatny sekret: ${retarget(privateSecret)}` : '',
        evidence ? `Twój ślad: ${retarget(evidence.title)} — ${retarget(evidence.description)}` : '',
        contradictionEvidence ? `Pamiętasz też: ${retarget(contradictionEvidence.title)} potwierdza, że „${retarget(contradiction?.claim ?? '')}” nie trzyma się faktów.` : '',
        witnessPack ? `Dodatkowa informacja: ${retarget(witnessPack)}` : '',
      ].filter(Boolean).join(' ');

      return {
        id: `pp-${idx}`,
        nick,
        roleTitle: isCulprit ? 'SABOTAŻYSTA / SPRAWCA' : `ŚWIADEK · ${suspect?.role || 'Z TAJEMNICĄ'}`,
        isCulprit,
        secret: isCulprit ? culpritBrief : witnessBrief,
        objective: isCulprit
          ? 'Przechytrz stół. Odpowiadaj konkretnie, nie zmieniaj wersji i nie dopuść do połączenia dwóch kluczowych dowodów.'
          : witnessObjectives[Math.max(0, witnessIndex) % witnessObjectives.length],
        item: settings.mechanics.evidenceAndItems ? ITEM_POOL[(safeSeed + idx) % ITEM_POOL.length] : '',
        forbiddenWord: settings.mechanics.forbiddenWord
          ? FORBIDDEN_WORD_POOL[(safeSeed + idx) % FORBIDDEN_WORD_POOL.length]
          : '',
        voteTarget: '',
      };
    }),
    currentIndex: 0,
    tension: Math.min(88, settings.intensity * 8 + 12),
    finale: null,
  };
}
