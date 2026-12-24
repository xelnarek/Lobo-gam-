import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
// @ts-ignore Node 24 provides the built-in SQLite module; the repository pins older Node typings.
import { DatabaseSync } from 'node:sqlite';
import test from 'node:test';
import {
  clearUserArchiveFromD1,
  getLeaderboardFromD1,
  getUserArchiveFromD1,
  recordPassPlayInD1,
  recordSoloCaseInD1,
  type D1Database,
  type D1PreparedStatement,
  type D1Result,
  type D1Value,
} from './archive';

class SqliteStatement implements D1PreparedStatement {
  private values: D1Value[] = [];
  constructor(private readonly db: DatabaseSync, private readonly sql: string) {}
  bind(...values: D1Value[]): D1PreparedStatement { this.values = values; return this; }
  async first<T>(): Promise<T | null> {
    return (this.db.prepare(this.sql).get(...(this.values as never[])) as T | undefined) ?? null;
  }
  async all<T>(): Promise<{ results: T[] }> {
    return { results: this.db.prepare(this.sql).all(...(this.values as never[])) as T[] };
  }
  async run() {
    const result = this.db.prepare(this.sql).run(...(this.values as never[]));
    return { success: true, meta: { changes: Number(result.changes) } };
  }
}

class SqliteD1 implements D1Database {
  constructor(readonly db: DatabaseSync) {}
  prepare(query: string): D1PreparedStatement { return new SqliteStatement(this.db, query); }
  async batch(statements: D1PreparedStatement[]): Promise<D1Result[]> {
    this.db.exec('BEGIN');
    try {
      const results = [];
      for (const statement of statements) results.push(await statement.run());
      this.db.exec('COMMIT');
      return results;
    } catch (error) {
      this.db.exec('ROLLBACK');
      throw error;
    }
  }
}

function createDb() {
  const db = new DatabaseSync(':memory:');
  db.exec(readFileSync(new URL('../migrations/0001_archive.sql', import.meta.url), 'utf8'));
  return { db, d1: new SqliteD1(db) };
}

const user = { uid: 'firebase-user-1', email: 'test@example.com', displayName: 'Detektyw' };
const solo = {
  gameId: 'solo-game-1', title: 'Ostatnia noc', theme: 'noir', mode: 'solo_action',
  won: true, score: 240, maxScore: 300, rankTitle: 'Analityk', culpritName: 'Jan',
  motive: 'Zemsta', method: 'Otrucie',
};

test('D1 archive persists solo cases and increments stats exactly once for duplicate game IDs', async () => {
  const { db, d1 } = createDb();
  try {
    assert.deepEqual(await recordSoloCaseInD1(d1, user, solo), { saved: true });
    assert.deepEqual(await recordSoloCaseInD1(d1, user, solo), { saved: false });
    const archive = await getUserArchiveFromD1(d1, user.uid);
    assert.deepEqual(archive.stats, {
      played: 1, won: 1, bestScore: 240, totalScore: 240, currentStreak: 1, bestStreak: 1,
    });
    assert.equal(archive.soloHistory.length, 1);
    assert.equal(archive.soloHistory[0].id, solo.gameId);
    assert.equal(archive.soloHistory[0].maxScore, 300);
    assert.equal(archive.soloHistory[0].culpritName, 'Jan');
  } finally { db.close(); }
});

test('D1 Pass & Play history is idempotent and leaderboard uses safe bounded limits', async () => {
  const { db, d1 } = createDb();
  try {
    const entry = {
      gameId: 'pass-game-1', title: 'Hotel', theme: 'hotel', playerCount: 4,
      modeVariant: 'saboteur' as const, won: false, culpritName: 'Marek',
    };
    assert.deepEqual(await recordPassPlayInD1(d1, user, entry), { saved: true });
    assert.deepEqual(await recordPassPlayInD1(d1, user, entry), { saved: false });
    await recordSoloCaseInD1(d1, user, solo);
    const archive = await getUserArchiveFromD1(d1, user.uid);
    assert.equal(archive.passPlayHistory.length, 1);
    assert.equal(archive.passPlayHistory[0].playerCount, 4);
    assert.equal(archive.passPlayHistory[0].modeVariant, 'saboteur');
    assert.equal((await getLeaderboardFromD1(d1, 999))[0].displayName, 'Detektyw');
  } finally { db.close(); }
});

test('D1 empty archive and clear operation preserve the user but remove game records and stats', async () => {
  const { db, d1 } = createDb();
  try {
    assert.equal((await getUserArchiveFromD1(d1, 'missing')).soloHistory.length, 0);
    await recordSoloCaseInD1(d1, user, solo);
    await recordPassPlayInD1(d1, user, {
      gameId: 'pass-game-2', title: 'Dom', theme: 'classic', playerCount: 2,
      modeVariant: 'coop_npc', won: true, culpritName: 'Anna',
    });
    assert.deepEqual(await clearUserArchiveFromD1(d1, user.uid), { deleted: true });
    assert.equal((await getUserArchiveFromD1(d1, user.uid)).soloHistory.length, 0);
    assert.equal((await getUserArchiveFromD1(d1, user.uid)).stats.played, 0);
    assert.deepEqual(await clearUserArchiveFromD1(d1, 'missing'), { deleted: false });
  } finally { db.close(); }
});
