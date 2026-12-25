import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
// @ts-ignore Node 24 provides the built-in SQLite module; the repository pins older Node typings.
import { DatabaseSync } from 'node:sqlite';
import test from 'node:test';
import type { FirebaseAuthResult } from './firebase-auth';
import { handleArchiveRequest } from './archive-handler';
import type { D1Database, D1PreparedStatement, D1Result, D1Value } from './archive';

class Statement implements D1PreparedStatement {
  private values: D1Value[] = [];
  constructor(private readonly db: DatabaseSync, private readonly sql: string) {}
  bind(...values: D1Value[]): D1PreparedStatement { this.values = values; return this; }
  async first<T>(): Promise<T | null> {
    return (this.db.prepare(this.sql).get(...(this.values as never[])) as T | undefined) ?? null;
  }
  async all<T>(): Promise<D1Result<T>> {
    return { results: this.db.prepare(this.sql).all(...(this.values as never[])) as T[] };
  }
  async run(): Promise<D1Result> {
    const result = this.db.prepare(this.sql).run(...(this.values as never[]));
    return { success: true, meta: { changes: Number(result.changes) } };
  }
}
class TestD1 implements D1Database {
  constructor(readonly db: DatabaseSync) {}
  prepare(sql: string): D1PreparedStatement { return new Statement(this.db, sql); }
  async batch(statements: D1PreparedStatement[]): Promise<D1Result[]> {
    this.db.exec('BEGIN');
    try {
      const results: D1Result[] = [];
      for (const statement of statements) results.push(await statement.run());
      this.db.exec('COMMIT');
      return results;
    } catch (error) {
      this.db.exec('ROLLBACK');
      throw error;
    }
  }
}
function setup() {
  const sqlite = new DatabaseSync(':memory:');
  sqlite.exec(readFileSync(new URL('../migrations/0001_archive.sql', import.meta.url), 'utf8'));
  const db = new TestD1(sqlite);
  const verify = async (authorization: string | null): Promise<FirebaseAuthResult> =>
    authorization === 'Bearer valid-test-token'
      ? { ok: true, user: { uid: 'uid-1', email: 'user@example.com', name: 'Śledczy' }, claims: {
          iss: 'https://securetoken.google.com/lobo-test', aud: 'lobo-test',
          exp: 2_000_000_000, iat: 1_900_000_000, auth_time: 1_900_000_000, sub: 'uid-1',
        } }
      : { ok: false, status: 401, error: 'Invalid token.' };
  return { sqlite, db, options: { db, projectId: 'lobo-test', verify } };
}
const authHeaders = { Authorization: 'Bearer valid-test-token' };

test('archive handler saves once, returns history and stats, and clears user archive', async () => {
  const { sqlite, options } = setup();
  try {
    const payload = {
      kind: 'solo', gameId: 'route-game-1', title: 'Ostatnia noc', theme: 'noir',
      mode: 'solo_action', won: true, score: 230, maxScore: 300, rankTitle: 'Analityk',
      culpritName: 'Jan', motive: 'Zemsta', method: 'Otrucie',
    };
    const post = () => handleArchiveRequest(new Request('https://lobo.test/api/archive', {
      method: 'POST', headers: { ...authHeaders, 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    }), options);
    assert.deepEqual(await (await post()).json(), { ok: true, saved: true });
    assert.deepEqual(await (await post()).json(), { ok: true, saved: false });

    const get = await handleArchiveRequest(new Request('https://lobo.test/api/archive', {
      headers: authHeaders,
    }), options);
    const archive = await get.json() as {
      stats: { played: number; won: number; bestScore: number };
      soloHistory: Array<{ id: string; culpritName: string }>;
    };
    assert.deepEqual(archive.stats, {
      played: 1, won: 1, bestScore: 230, totalScore: 230, currentStreak: 1, bestStreak: 1,
    });
    assert.equal(archive.soloHistory.length, 1);
    assert.equal(archive.soloHistory[0].id, 'route-game-1');
    assert.equal(archive.soloHistory[0].culpritName, 'Jan');

    const cleared = await handleArchiveRequest(new Request('https://lobo.test/api/archive', {
      method: 'DELETE', headers: authHeaders,
    }), options);
    assert.deepEqual(await cleared.json(), { ok: true, deleted: true });
  } finally { sqlite.close(); }
});

test('archive handler rejects unauthenticated access, malformed bodies and oversized payloads', async () => {
  const { sqlite, options } = setup();
  try {
    const denied = await handleArchiveRequest(new Request('https://lobo.test/api/archive'), options);
    assert.equal(denied.status, 401);
    const malformed = await handleArchiveRequest(new Request('https://lobo.test/api/archive', {
      method: 'POST', headers: authHeaders, body: '{',
    }), options);
    assert.equal(malformed.status, 400);
    const invalid = await handleArchiveRequest(new Request('https://lobo.test/api/archive', {
      method: 'POST', headers: authHeaders, body: JSON.stringify({ kind: 'solo', gameId: '' }),
    }), options);
    assert.equal(invalid.status, 400);
    const large = await handleArchiveRequest(new Request('https://lobo.test/api/archive', {
      method: 'POST', headers: { ...authHeaders, 'Content-Type': 'application/json' },
      body: JSON.stringify({ huge: 'x'.repeat(33_000) }),
    }), options);
    assert.equal(large.status, 413);
  } finally { sqlite.close(); }
});

test('public leaderboard route does not require user authentication', async () => {
  const { sqlite, options } = setup();
  try {
    const response = await handleArchiveRequest(new Request(
      'https://lobo.test/api/archive?scope=leaderboard'
    ), options);
    assert.equal(response.status, 200);
    assert.deepEqual(await response.json(), { leaderboard: [] });
  } finally { sqlite.close(); }
});
