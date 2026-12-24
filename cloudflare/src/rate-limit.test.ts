import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
// @ts-ignore Node 24 provides the built-in SQLite module; the repository pins older Node typings.
import { DatabaseSync } from 'node:sqlite';
import test from 'node:test';
import { enforceAiRateLimitD1 } from './rate-limit';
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
  sqlite.exec(readFileSync(new URL('../migrations/0002_rate_limit.sql', import.meta.url), 'utf8'));
  return { sqlite, db: new TestD1(sqlite) };
}
const request = (ip: string) => new Request('https://lobo.test/api/gm/intro', {
  headers: { 'CF-Connecting-IP': ip },
});

test('D1 AI rate limit allows 20 requests and blocks the 21st for one IP', async () => {
  const { sqlite, db } = setup();
  try {
    for (let i = 0; i < 20; i++) {
      assert.equal(await enforceAiRateLimitD1(db, request('203.0.113.10'), 1_800_000_000_000), null);
    }
    const blocked = await enforceAiRateLimitD1(db, request('203.0.113.10'), 1_800_000_000_000);
    assert.equal(blocked?.status, 429);
    assert.equal(blocked?.headers.get('Retry-After'), '60');
  } finally { sqlite.close(); }
});

test('D1 AI rate limit isolates client IPs and opens a fresh minute window', async () => {
  const { sqlite, db } = setup();
  try {
    for (let i = 0; i < 20; i++) {
      await enforceAiRateLimitD1(db, request('203.0.113.10'), 1_800_000_000_000);
    }
    assert.equal(await enforceAiRateLimitD1(db, request('203.0.113.11'), 1_800_000_000_000), null);
    assert.equal(await enforceAiRateLimitD1(db, request('203.0.113.10'), 1_800_000_060_000), null);
    const count = sqlite.prepare('SELECT COUNT(*) AS n FROM rate_limit_buckets').get() as { n: number };
    assert.equal(count.n, 2);
  } finally { sqlite.close(); }
});
