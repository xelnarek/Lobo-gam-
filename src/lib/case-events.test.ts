import assert from 'node:assert/strict';
import { test } from 'node:test';
import { generateCaseEvent, resolveCaseEventVotes } from './case-events';

test('events are deterministic for the same case and sequence', () => {
  assert.deepEqual(generateCaseEvent('game-123', 3), generateCaseEvent('game-123', 3));
  assert.notEqual(generateCaseEvent('game-123', 3).id, generateCaseEvent('game-456', 3).id);
});

test('the first seven event cards rotate without repetition', () => {
  const events = Array.from({ length: 7 }, (_, index) => generateCaseEvent('game-rotation', index + 1));
  assert.equal(new Set(events.map((event) => event.title)).size, 7);
  assert.equal(new Set(events.map((event) => event.id)).size, 7);
});

test('multiplayer event resolution follows the majority choice', () => {
  const event = generateCaseEvent('game-majority', 1, 'multiplayer');
  const result = resolveCaseEventVotes(event, {
    playerA: event.options[1].id,
    playerB: event.options[1].id,
    playerC: event.options[0].id,
  });
  assert.equal(result.option.id, event.options[1].id);
  assert.equal(result.counts.secure, 1);
  assert.equal(result.counts.risk, 2);
  assert.equal(result.voteCount, 3);
});

test('ties or empty ballots choose the cautious first option', () => {
  const event = generateCaseEvent('game-tie', 2, 'multiplayer');
  assert.equal(resolveCaseEventVotes(event, { a: 'secure', b: 'risk' }).option.id, event.options[0].id);
  const empty = resolveCaseEventVotes(event, {});
  assert.equal(empty.option.id, event.options[0].id);
  assert.equal(empty.voteCount, 0);
});
