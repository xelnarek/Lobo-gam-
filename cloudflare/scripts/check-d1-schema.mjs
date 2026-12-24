import { readFileSync } from 'node:fs';
import { DatabaseSync } from 'node:sqlite';

const sql = readFileSync(new URL('../migrations/0001_archive.sql', import.meta.url), 'utf8');
const db = new DatabaseSync(':memory:');
db.exec(sql);
const rows = db.prepare("SELECT name FROM sqlite_master WHERE type='table'").all();
const names = new Set(rows.map((row) => row.name));
const required = ['users', 'player_stats', 'solo_cases', 'pass_play_archive'];
const missing = required.filter((name) => !names.has(name));
if (missing.length) {
  throw new Error('D1 archive schema missing tables: ' + missing.join(', '));
}
const indexes = db.prepare("SELECT name FROM sqlite_master WHERE type='index'").all().map((row) => row.name);
for (const name of ['solo_cases_user_created_idx', 'pass_play_user_created_idx']) {
  if (!indexes.includes(name)) throw new Error('D1 archive schema missing index: ' + name);
}
console.log('D1 archive schema OK:', required.join(', '));
db.close();
