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
  const cleanNicks = nicks.map((n) => n.trim()).filter(Boolean).slice(0, 8);
  const bp = pickCase(settings.theme, seed);
  const culpritIdx = Math.abs(seed) % cleanNicks.length;
  const culpritId = `pp-${culpritIdx}`;
  const culpritName = cleanNicks[culpritIdx];

  return {
    schemaVersion: SCHEMA_VERSION,
    gameId: makeClientGameId(seed),
    settings,
    caseTitle: bp.title,
    settingLabel: bp.settingLabel,
    spark: bp.spark,
    narration: bp.narration,
    culpritId,
    culpritName,
    motive: bp.plan.motive,
    method: bp.plan.crimeMethod,
    truthSummary: bp.truthSummary,
    penaltySuggestion: pickLocalPenalty(settings, seed),
    twists: pickLocalTwists(4, seed),
    activeTwistIndex: -1,
    stage: 'deal',
    players: cleanNicks.map((nick, idx) => {
      const isCulprit = idx === culpritIdx;
      const suspect = bp.suspects[idx % Math.max(1, bp.suspects.length)];
      const privateSecret = suspect
        ? bp.plan.npcSecrets.find((item) => item.npcId === suspect.id)?.secret
        : undefined;
      const evidence = bp.evidence[(Math.abs(seed) + idx) % Math.max(1, bp.evidence.length)];
      const witnessPack = idx % 2 === 0 ? bp.coopClues.packA : bp.coopClues.packB;
      return {
        id: `pp-${idx}`,
        nick,
        roleTitle: isCulprit ? 'SPRAWCA / SABOTAŻYSTA' : `ŚWIADEK · ${suspect?.role || 'Z TAJEMNICĄ'}`,
        isCulprit,
        secret: isCulprit
          ? `To Ty stoisz za sprawą „${bp.title}”. Metoda: ${bp.plan.crimeMethod}. Motyw: ${bp.plan.motive}. Nie przyznawaj się do dostępu ani do godziny zdarzenia.`
          : [
              suspect ? `Znasz słaby punkt wersji: ${suspect.name} (${suspect.role}).` : '',
              privateSecret || witnessPack,
              evidence ? `Zwróć uwagę na ślad: ${evidence.title}.` : '',
            ].filter(Boolean).join(' '),
        objective: isCulprit
          ? 'Przetrwaj głosowanie. Mieszaj w osi czasu, ale nie zmieniaj wersji co drugie zdanie.'
          : `Wykorzystaj swoją własną wiedzę. Porównaj ją z innymi, ale nie pokazuj od razu wszystkich kart. ${witnessPack}`,
        item: settings.mechanics.evidenceAndItems ? ITEM_POOL[(seed + idx) % ITEM_POOL.length] : '',
        forbiddenWord: settings.mechanics.forbiddenWord ? FORBIDDEN_WORD_POOL[(seed + idx) % FORBIDDEN_WORD_POOL.length] : '',
        voteTarget: '',
      };
    }),
    currentIndex: 0,
    tension: settings.intensity * 8,
    finale: null,
  };
}
