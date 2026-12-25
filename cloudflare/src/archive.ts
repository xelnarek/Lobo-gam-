/**
 * D1 implementation of the LOBO archive repository.
 *
 * Deliberately dependency-injected: this module does not select a runtime binding
 * and is not wired into the existing PostgreSQL path until Worker integration tests pass.
 * Firebase remains responsible for live rooms and multiplayer state.
 */
export interface D1Result<T = unknown> {
  results?: T[];
  success?: boolean;
  meta?: { changes?: number };
}

export type D1Value = string | number | null | ArrayBuffer | ArrayBufferView;

export interface D1PreparedStatement {
  bind(...values: D1Value[]): D1PreparedStatement;
  first<T = Record<string, unknown>>(): Promise<T | null>;
  all<T = Record<string, unknown>>(): Promise<D1Result<T>>;
  run(): Promise<D1Result>;
}

export interface D1Database {
  prepare(query: string): D1PreparedStatement;
  batch(statements: D1PreparedStatement[]): Promise<D1Result[]>;
}

export class D1ArchiveError extends Error {
  constructor(message: string, options?: { cause?: unknown }) {
    super(message, options);
    this.name = 'D1ArchiveError';
  }
}

export interface ArchiveUserInput {
  uid: string;
  email: string | null;
  displayName: string | null;
}

export interface SaveSoloCaseInput {
  gameId: string;
  title: string;
  theme: string;
  mode: string;
  won: boolean;
  score: number;
  maxScore: number;
  rankTitle: string;
  culpritName: string;
  motive: string;
  method: string;
}

export interface SavePassPlayInput {
  gameId: string;
  title: string;
  theme: string;
  playerCount: number;
  modeVariant: 'saboteur' | 'coop_npc';
  won: boolean;
  culpritName: string;
}

export interface LeaderboardEntry {
  displayName: string;
  bestScore: number;
  won: number;
  played: number;
}

interface UserRow { id: number }
interface StatsRow {
  played: number;
  won: number;
  best_score: number;
  total_score: number;
  current_streak: number;
  best_streak: number;
}
interface SoloRow {
  id: string; title: string; theme: string; mode: string; won: number;
  score: number; max_score: number; rank_title: string; culprit_name: string; created_at: string;
}
interface PassPlayRow {
  id: string; title: string; theme: string; player_count: number; mode_variant: string;
  won: number; culprit_name: string; created_at: string;
}

const DEFAULT_STATS = {
  played: 0, won: 0, bestScore: 0, totalScore: 0, currentStreak: 0, bestStreak: 0,
};

function dateIso(value: string): string {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? new Date(0).toISOString() : date.toISOString();
}

async function ensureUser(db: D1Database, user: ArchiveUserInput): Promise<UserRow> {
  const row = await db.prepare(`
    INSERT INTO users (uid, email, display_name)
    VALUES (?, ?, ?)
    ON CONFLICT(uid) DO UPDATE SET
      email = excluded.email,
      display_name = excluded.display_name,
      updated_at = strftime('%Y-%m-%dT%H:%M:%fZ','now')
    RETURNING id
  `).bind(user.uid, user.email, user.displayName).first<UserRow>();
  if (!row || !Number.isInteger(row.id)) throw new Error('D1 did not return the archive user id.');
  return row;
}

export async function recordSoloCaseInD1(
  db: D1Database, user: ArchiveUserInput, entry: SaveSoloCaseInput
): Promise<{ saved: boolean }> {
  try {
    const userRow = await ensureUser(db, user);
    // D1 batch is transactional. The second statement runs only when the immediately
    // preceding INSERT actually inserted a row (SQLite changes() = 1), so duplicate
    // game IDs cannot increment stats twice and a failed stats update rolls back the case.
    const results = await db.batch([
      db.prepare(`
        INSERT INTO solo_cases (
          user_id, game_id, title, theme, mode, won, score, max_score,
          rank_title, culprit_name, motive, method
        ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        ON CONFLICT(game_id) DO NOTHING
      `).bind(
        userRow.id, entry.gameId, entry.title, entry.theme, entry.mode, Number(entry.won),
        entry.score, entry.maxScore, entry.rankTitle, entry.culpritName, entry.motive, entry.method
      ),
      db.prepare(`
        INSERT INTO player_stats (
          user_id, played, won, best_score, total_score, current_streak, best_streak
        )
        SELECT ?, 1, ?, ?, ?, ?, ?
        WHERE changes() = 1
        ON CONFLICT(user_id) DO UPDATE SET
          played = player_stats.played + 1,
          won = player_stats.won + excluded.won,
          best_score = MAX(player_stats.best_score, excluded.best_score),
          total_score = player_stats.total_score + excluded.total_score,
          current_streak = CASE WHEN excluded.won = 1 THEN player_stats.current_streak + 1 ELSE 0 END,
          best_streak = MAX(
            player_stats.best_streak,
            CASE WHEN excluded.won = 1 THEN player_stats.current_streak + 1 ELSE 0 END
          ),
          updated_at = strftime('%Y-%m-%dT%H:%M:%fZ','now')
      `).bind(userRow.id, Number(entry.won), entry.score, entry.score, Number(entry.won), Number(entry.won)),
    ]);
    return { saved: (results[0]?.meta?.changes ?? 0) > 0 };
  } catch (error) {
    throw new D1ArchiveError('Nie udało się zapisać sprawy w archiwum D1.', { cause: error });
  }
}

export async function recordPassPlayInD1(
  db: D1Database, user: ArchiveUserInput, entry: SavePassPlayInput
): Promise<{ saved: boolean }> {
  try {
    const userRow = await ensureUser(db, user);
    const inserted = await db.prepare(`
      INSERT INTO pass_play_archive (
        user_id, game_id, title, theme, player_count, mode_variant, won, culprit_name
      ) VALUES (?, ?, ?, ?, ?, ?, ?, ?)
      ON CONFLICT(game_id) DO NOTHING
      RETURNING id
    `).bind(
      userRow.id, entry.gameId, entry.title, entry.theme, entry.playerCount,
      entry.modeVariant, Number(entry.won), entry.culpritName
    ).first<{ id: number }>();
    return { saved: Boolean(inserted) };
  } catch (error) {
    throw new D1ArchiveError('Nie udało się zapisać partii Pass & Play w D1.', { cause: error });
  }
}

export async function getUserArchiveFromD1(db: D1Database, uid: string) {
  try {
    const user = await db.prepare('SELECT id FROM users WHERE uid = ? LIMIT 1').bind(uid).first<UserRow>();
    if (!user) return { stats: { ...DEFAULT_STATS }, soloHistory: [], passPlayHistory: [] };

    const [statsResult, soloResult, passResult] = await Promise.all([
      db.prepare(`
        SELECT played, won, best_score, total_score, current_streak, best_streak
        FROM player_stats WHERE user_id = ? LIMIT 1
      `).bind(user.id).first<StatsRow>(),
      db.prepare(`
        SELECT game_id AS id, title, theme, mode, won, score, max_score,
          rank_title, culprit_name, created_at
        FROM solo_cases WHERE user_id = ? ORDER BY created_at DESC LIMIT 50
      `).bind(user.id).all<SoloRow>(),
      db.prepare(`
        SELECT game_id AS id, title, theme, player_count, mode_variant, won,
          culprit_name, created_at
        FROM pass_play_archive WHERE user_id = ? ORDER BY created_at DESC LIMIT 30
      `).bind(user.id).all<PassPlayRow>(),
    ]);

    const s = statsResult ?? {
      played: 0, won: 0, best_score: 0, total_score: 0, current_streak: 0, best_streak: 0,
    };
    return {
      stats: {
        played: s.played, won: s.won, bestScore: s.best_score, totalScore: s.total_score,
        currentStreak: s.current_streak, bestStreak: s.best_streak,
      },
      soloHistory: (soloResult.results ?? []).map((row) => ({
        schemaVersion: 1, id: row.id, dateIso: dateIso(row.created_at), title: row.title,
        theme: row.theme, mode: row.mode, won: Boolean(row.won), score: row.score,
        maxScore: row.max_score, rankTitle: row.rank_title, culpritName: row.culprit_name,
      })),
      passPlayHistory: (passResult.results ?? []).map((row) => ({
        id: row.id, dateIso: dateIso(row.created_at), title: row.title, theme: row.theme,
        playerCount: row.player_count, modeVariant: row.mode_variant, won: Boolean(row.won),
        culpritName: row.culprit_name,
      })),
    };
  } catch (error) {
    throw new D1ArchiveError('Nie udało się odczytać archiwum D1.', { cause: error });
  }
}

export async function getLeaderboardFromD1(
  db: D1Database, limit = 10
): Promise<LeaderboardEntry[]> {
  try {
    const result = await db.prepare(`
      SELECT COALESCE(NULLIF(TRIM(users.display_name), ''), 'Anonimowy Śledczy') AS display_name,
        player_stats.best_score, player_stats.won, player_stats.played
      FROM player_stats
      INNER JOIN users ON player_stats.user_id = users.id
      ORDER BY player_stats.best_score DESC, player_stats.won DESC
      LIMIT ?
    `).bind(Math.max(1, Math.min(25, Math.trunc(limit) || 10))).all<{
      display_name: string; best_score: number; won: number; played: number;
    }>();
    return (result.results ?? []).map((row) => ({
      displayName: row.display_name, bestScore: row.best_score, won: row.won, played: row.played,
    }));
  } catch (error) {
    throw new D1ArchiveError('Nie udało się odczytać rankingu D1.', { cause: error });
  }
}

export async function clearUserArchiveFromD1(
  db: D1Database, uid: string
): Promise<{ deleted: boolean }> {
  try {
    const user = await db.prepare('SELECT id FROM users WHERE uid = ? LIMIT 1').bind(uid).first<UserRow>();
    if (!user) return { deleted: false };
    await db.batch([
      db.prepare('DELETE FROM solo_cases WHERE user_id = ?').bind(user.id),
      db.prepare('DELETE FROM pass_play_archive WHERE user_id = ?').bind(user.id),
      db.prepare('DELETE FROM player_stats WHERE user_id = ?').bind(user.id),
    ]);
    return { deleted: true };
  } catch (error) {
    throw new D1ArchiveError('Nie udało się wyczyścić archiwum D1.', { cause: error });
  }
}
