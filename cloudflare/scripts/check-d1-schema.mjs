import { readFileSync } from 'node:fs';
import { DatabaseSync } from 'node:sqlite';

const db = new DatabaseSync(':memory:');
for (const migration of ['0001_archive.sql', '0002_rate_limit.sql']) {
  db.exec(readFileSync(new URL(`../migrations/${migration}`, import.meta.url), 'utf8'));
}
const rows = db.prepare("SELECT name FROM sqlite_master WHERE type='table'").all();
const names = new Set(rows.map((row) => row.name));
const required = ['users', 'player_stats', 'solo_cases', 'pass_play_archive', 'rate_limit_buckets'];
const missing = required.filter((name) => !names.has(name));
if (missing.length) {
  throw new Error('D1 schema missing tables: ' + missing.join(', '));
}
const indexes = db.prepare("SELECT name FROM sqlite_master WHERE type='index'").all().map((row) => row.name);
for (const name of [
  'solo_cases_user_created_idx',
  'pass_play_user_created_idx',
  'rate_limit_buckets_expires_idx',
]) {
  if (!indexes.includes(name)) throw new Error('D1 schema missing index: ' + name);
}
console.log('D1 schema OK:', required.join(', '));
db.close();
