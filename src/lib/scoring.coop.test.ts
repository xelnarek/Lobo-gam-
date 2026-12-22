import assert from 'node:assert/strict';
import test from 'node:test';
import { tallyCooperativeVotes } from './scoring';

const players = [
  { uid: 'p1', nick: 'Ada' },
  { uid: 'p2', nick: 'Borys' },
  { uid: 'p3', nick: 'Celina' },
];

test('cooperative verdict counts NPC suspect IDs, not player IDs', () => {
  const result = tallyCooperativeVotes(
    players,
    { p1: 'npc-a', p2: 'npc-a', p3: 'npc-b' },
    'npc-a',
    ['npc-a', 'npc-b', 'npc-c']
  );
  assert.equal(result.culpritCaught, true);
  assert.deepEqual(result.topVotedUids, ['npc-a']);
  assert.ok(result.awards.every((award) => award.correct));
});

test('cooperative ties return only the leading NPC suspects', () => {
  const result = tallyCooperativeVotes(
    players,
    { p1: 'npc-a', p2: 'npc-b', p3: 'not-an-npc' },
    '',
    ['npc-a', 'npc-b', 'npc-c']
  );
  assert.equal(result.isTie, true);
  assert.deepEqual(new Set(result.topVotedUids), new Set(['npc-a', 'npc-b']));
});

test('cooperative tally ignores invalid targets and spectators', () => {
  const result = tallyCooperativeVotes(
    [...players, { uid: 'spectator', nick: 'Widmo', isSpectator: true }],
    { p1: 'npc-a', p2: 'player-id', p3: 'npc-b', spectator: 'npc-a' },
    'npc-a',
    ['npc-a', 'npc-b']
  );
  assert.equal(result.topVotedUids.length, 2);
  assert.equal(result.culpritCaught, false);
  assert.equal(result.awards.length, 3);
});
