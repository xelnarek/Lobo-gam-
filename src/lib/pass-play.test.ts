import assert from 'node:assert/strict';
import test from 'node:test';
import { DEFAULT_SETTINGS } from './constants';
import { buildPassPlaySession } from './pass-play';
import { scorePassPlayVotes } from './scoring';

test('Pass & Play rotates through existing cases in the same theme', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const first = buildPassPlaySession(settings, ['Ada', 'Borys'], 1);
  const second = buildPassPlaySession(settings, ['Ada', 'Borys'], 2);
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
  assert.equal(session.culpritName, 'Ada');
  assert.ok(session.truthSummary.includes(session.culpritName));
  assert.ok(!session.truthSummary.includes('Halina Kowalska'));
  assert.ok(session.contradiction?.includes(session.culpritName));
});

test('Pass & Play reveals evidence progressively across three acts', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys', 'Celina'], 3);
  assert.equal(session.twists.length, 3);
  assert.ok((session.revealedEvidenceIds ?? []).length < (session.publicEvidence ?? []).length);
  assert.ok((session.publicEvidence ?? []).every((item) => item.unlockRound >= 1));
});

test('a two-player round can be decided when the saboteur abstains', () => {
  const settings = { ...DEFAULT_SETTINGS, theme: 'prl' as const, mode: 'pass_play' as const };
  const session = buildPassPlaySession(settings, ['Ada', 'Borys'], 1);
  const votes = session.players.map((player) => ({
    ...player,
    voteTarget: player.isCulprit ? '' : session.culpritId,
  }));
  const scored = scorePassPlayVotes(votes, session.culpritId);
  assert.equal(scored.culpritCaught, true);
});
