import {
  SCHEMA_VERSION,
  type PassPlayActiveState,
  type SoloActiveState,
  type SoloHistoryEntry,
  type SoloStats,
} from '@/src/types/game';

const KEYS = {
  active: 'lobo_soloActive_v1',
  passPlay: 'lobo_passPlay_v1',
  history: 'lobo_soloHistory_v1',
  stats: 'lobo_soloStats_v1',
  pastThemes: 'lobo_pastThemes_v1',
  profile: 'lobo_profile_v1',
};

export interface PlayerProfile {
  nick: string;
  trait: string;
  color: string;
  avatar: string;
}

export interface ArchiveExportBundle {
  schemaVersion: number;
  exportedAt: string;
  history: SoloHistoryEntry[];
  stats: SoloStats;
  pastThemes: string[];
  profile: PlayerProfile;
}

const DEFAULT_STATS: SoloStats = {
  schemaVersion: SCHEMA_VERSION,
  played: 0,
  won: 0,
  bestScore: 0,
  totalScore: 0,
  currentStreak: 0,
  bestStreak: 0,
};

function safeRead<T>(key: string, fallback: T): T {
  if (typeof window === 'undefined') return fallback;
  try {
    const raw = window.localStorage.getItem(key);
    if (!raw) return fallback;
    return JSON.parse(raw) as T;
  } catch {
    return fallback;
  }
}

function safeWrite(key: string, value: unknown): { ok: boolean; quotaExceeded?: boolean } {
  if (typeof window === 'undefined') return { ok: false };
  try {
    window.localStorage.setItem(key, JSON.stringify(value));
    return { ok: true };
  } catch (err) {
    const isQuota =
      err instanceof DOMException &&
      (err.name === 'QuotaExceededError' || err.name === 'NS_ERROR_DOM_QUOTA_REACHED');
    return { ok: false, quotaExceeded: isQuota };
  }
}

function safeRemove(key: string): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.removeItem(key);
  } catch {
    // Ignore removal errors
  }
}

export function loadSoloActive(): SoloActiveState | null {
  const data = safeRead<Partial<SoloActiveState> | null>(KEYS.active, null);
  if (!data || data.schemaVersion !== SCHEMA_VERSION || !data.gameId || !data.settings || !data.caseData) {
    return null;
  }
  return {
    ...(data as SoloActiveState),
    interrogationChoices: Array.isArray(data.interrogationChoices) ? data.interrogationChoices : [],
    tension: typeof data.tension === 'number' ? data.tension : data.settings.intensity * 8,
    npcStates: data.npcStates && typeof data.npcStates === 'object' ? data.npcStates : {},
    npcMemory: data.npcMemory && typeof data.npcMemory === 'object' ? data.npcMemory : {},
    burnedEvidenceIds: Array.isArray(data.burnedEvidenceIds) ? data.burnedEvidenceIds : [],
    confrontMistakes: typeof data.confrontMistakes === 'number' ? data.confrontMistakes : 0,
    confrontBonus: typeof data.confrontBonus === 'number' ? data.confrontBonus : 0,
    customQuestionsUsed: typeof data.customQuestionsUsed === 'number' ? data.customQuestionsUsed : 0,
    ambushFired: Boolean(data.ambushFired),
  };
}

export function saveSoloActive(state: SoloActiveState | null): { ok: boolean; quotaExceeded?: boolean } {
  if (!state) {
    safeRemove(KEYS.active);
    return { ok: true };
  }
  return safeWrite(KEYS.active, { ...state, schemaVersion: SCHEMA_VERSION });
}

export function loadPassPlay(): PassPlayActiveState | null {
  const data = safeRead<PassPlayActiveState | null>(KEYS.passPlay, null);
  if (!data || data.schemaVersion !== SCHEMA_VERSION || !data.gameId || !Array.isArray(data.players)) {
    return null;
  }
  return data;
}

export function savePassPlay(state: PassPlayActiveState | null): { ok: boolean; quotaExceeded?: boolean } {
  if (!state) {
    safeRemove(KEYS.passPlay);
    return { ok: true };
  }
  return safeWrite(KEYS.passPlay, { ...state, schemaVersion: SCHEMA_VERSION });
}

export function loadSoloHistory(): SoloHistoryEntry[] {
  const raw = safeRead<SoloHistoryEntry[]>(KEYS.history, []);
  if (!Array.isArray(raw)) return [];
  return raw.filter((e) => e && e.schemaVersion === SCHEMA_VERSION);
}

export function pushSoloHistory(entry: SoloHistoryEntry): SoloHistoryEntry[] {
  const prev = loadSoloHistory();
  const normalized: SoloHistoryEntry = { ...entry, schemaVersion: SCHEMA_VERSION };
  const next = [normalized, ...prev.filter((e) => e.id !== entry.id)].slice(0, 25);
  safeWrite(KEYS.history, next);
  return next;
}

export function loadSoloStats(): SoloStats {
  const raw = safeRead<Partial<SoloStats> | null>(KEYS.stats, null);
  if (!raw || raw.schemaVersion !== SCHEMA_VERSION) {
    return { ...DEFAULT_STATS };
  }
  return {
    schemaVersion: SCHEMA_VERSION,
    played: typeof raw.played === 'number' ? raw.played : 0,
    won: typeof raw.won === 'number' ? raw.won : 0,
    bestScore: typeof raw.bestScore === 'number' ? raw.bestScore : 0,
    totalScore: typeof raw.totalScore === 'number' ? raw.totalScore : 0,
    currentStreak: typeof raw.currentStreak === 'number' ? raw.currentStreak : 0,
    bestStreak: typeof raw.bestStreak === 'number' ? raw.bestStreak : 0,
  };
}

export function updateSoloStats(won: boolean, score: number): SoloStats {
  const prev = loadSoloStats();
  const currentStreak = won ? prev.currentStreak + 1 : 0;
  const next: SoloStats = {
    schemaVersion: SCHEMA_VERSION,
    played: prev.played + 1,
    won: prev.won + (won ? 1 : 0),
    bestScore: Math.max(prev.bestScore, score),
    totalScore: prev.totalScore + score,
    currentStreak,
    bestStreak: Math.max(prev.bestStreak, currentStreak),
  };
  safeWrite(KEYS.stats, next);
  return next;
}

export function loadPastThemes(): string[] {
  const raw = safeRead<string[]>(KEYS.pastThemes, []);
  return Array.isArray(raw) ? raw.filter((x) => typeof x === 'string') : [];
}

export function pushPastTheme(themeKey: string): string[] {
  const prev = loadPastThemes();
  const next = [themeKey, ...prev.filter((k) => k !== themeKey)].slice(0, 15);
  safeWrite(KEYS.pastThemes, next);
  return next;
}

export function loadProfile(): PlayerProfile {
  return safeRead<PlayerProfile>(KEYS.profile, {
    nick: '',
    trait: 'Trzyma pokerową twarz',
    color: '#d97706',
    avatar: '',
  });
}

export function saveProfile(profile: PlayerProfile): { ok: boolean; quotaExceeded?: boolean } {
  return safeWrite(KEYS.profile, profile);
}

export function resetArchive(): void {
  safeRemove(KEYS.active);
  safeRemove(KEYS.passPlay);
  safeRemove(KEYS.history);
  safeRemove(KEYS.stats);
  safeRemove(KEYS.pastThemes);
}

export function exportArchiveJson(): string {
  const bundle: ArchiveExportBundle = {
    schemaVersion: SCHEMA_VERSION,
    exportedAt: new Date().toISOString(),
    history: loadSoloHistory(),
    stats: loadSoloStats(),
    pastThemes: loadPastThemes(),
    profile: loadProfile(),
  };
  return JSON.stringify(bundle, null, 2);
}

export function importArchiveJson(rawJson: string): { ok: boolean; message: string } {
  try {
    const parsed = JSON.parse(rawJson) as Partial<ArchiveExportBundle>;
    if (!parsed || parsed.schemaVersion !== SCHEMA_VERSION) {
      return { ok: false, message: 'Nieobsługiwana wersja pliku archiwum.' };
    }
    if (Array.isArray(parsed.history)) {
      const valid = parsed.history.filter((e) => e && e.schemaVersion === SCHEMA_VERSION).slice(0, 25);
      safeWrite(KEYS.history, valid);
    }
    if (parsed.stats && parsed.stats.schemaVersion === SCHEMA_VERSION) {
      safeWrite(KEYS.stats, parsed.stats);
    }
    if (Array.isArray(parsed.pastThemes)) {
      safeWrite(KEYS.pastThemes, parsed.pastThemes.filter((x) => typeof x === 'string').slice(0, 15));
    }
    if (parsed.profile && typeof parsed.profile.nick === 'string') {
      safeWrite(KEYS.profile, parsed.profile);
    }
    return { ok: true, message: 'Archiwum wczytane poprawnie.' };
  } catch {
    return { ok: false, message: 'Uszkodzony plik JSON.' };
  }
}
