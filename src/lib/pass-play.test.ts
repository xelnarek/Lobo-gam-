import assert from 'node:assert/strict';
import test from 'node:test';
import { DEFAULT_SETTINGS } from './constants';
import { buildPassPlaySession } from './pass-play';
import { scorePassPlayVotes } from './scoring';

test('Pass & Play rotates through existing cases in the same theme', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const first = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 1);
  const second = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 2);
  assert.notEqual(first.caseTitle, second.caseTitle);
});

test('Pass & Play gives different witnesses distinct private information', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina', 'Daniel'], 1);
  const witnesses = session.players.filter((player) => !player.isCulprit);
  assert.ok(witnesses.length >= 2);
  assert.equal(new Set(witnesses.map((player) => player.secret)).size, witnesses.length);
  assert.ok(witnesses.every((player) => player.secret.length > 20));
});

test('the culprit receives both motive and method in the private brief', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 3);
  const culprit = session.players.find((player) => player.isCulprit);
  assert.ok(culprit);
  assert.ok(culprit.secret.includes(session.motive));
  assert.ok(culprit.secret.includes(session.method));
});


test('Pass & Play keeps the human saboteur consistent with the case truth', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 3);
  const saboteur = session.players.find((player) => player.isCulprit);
  assert.ok(saboteur);
  assert.equal(saboteur.id, session.culpritId);
  assert.equal(saboteur.nick, session.culpritName);
  assert.ok(saboteur.secret.includes('To Ty jesteś sabotażystą'));
  assert.ok(!session.truthSummary.includes('Czesław Wróbel'));
  assert.ok(session.contradiction && session.contradiction.length > 10);
  assert.ok(!session.contradiction?.includes('Czesław Wróbel'));
});

test('Pass & Play reveals evidence progressively across three acts', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 3);
  assert.equal(session.twists.length, 3);
  assert.ok((session.revealedEvidenceIds ?? []).length < (session.publicEvidence ?? []).length);
  assert.ok((session.publicEvidence ?? []).every((item) => item.unlockRound >= 1));
});

test('Pass & Play rejects two players because hidden-role voting needs at least three', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  assert.throws(
    () => buildPassPlaySession(settings, ['Ada', 'Borys'], 1),
    /co najmniej trzech różnych graczy/
  );
});


test('a unanimous abstention is a no-verdict tie, not a saboteur escape result', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 4);
  const abstentions = session.players.map((player) => ({ ...player, voteTarget: '' }));
  const result = scorePassPlayVotes(abstentions, session.culpritId);
  assert.equal(result.isTie, true);
  assert.equal(result.culpritCaught, false);
});
