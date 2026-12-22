import assert from 'node:assert/strict';
import { test } from 'node:test';
import { generateCaseEvent, resolveCaseEventVotes, selectEventEvidenceToReveal } from './case-events';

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


test('case-aware events carry the correct act, location, suspect and clue without revealing the culprit', () => {
  const evidence = [
    { id: 'ev-locked', title: 'Zamknięty rejestr', unlockRound: 3, isRevealed: false, burned: false },
    { id: 'ev-open', title: 'Paragon z kiosku', unlockRound: 1, isRevealed: false, burned: false },
  ];
  const event = generateCaseEvent('case-story', 2, 'solo', {
    caseTitle: 'Afera zaginionej pieczątki',
    theme: 'prl',
    settingLabel: 'Spółdzielnia, listopad 1983',
    suspects: [{ id: 'npc-halina', name: 'Halina K.', role: 'Księgowa' }],
    evidence,
  });
  assert.equal(event.actLabel, 'AKT I · ZAWIĄZANIE');
  assert.equal(event.caseTitle, 'Afera zaginionej pieczątki');
  assert.equal(event.settingLabel, 'Spółdzielnia, listopad 1983');
  assert.equal(event.focusSuspectName, 'Halina K.');
  assert.ok(event.focusEvidenceId === 'ev-open');
  assert.ok(event.caseAnchor?.includes('nie przesądza o winie'));
  assert.ok(!JSON.stringify(event).includes('culpritId'));
});

test('case-linked event reveals its own eligible clue before other evidence', () => {
  const event = {
    ...generateCaseEvent('target-clue', 3),
    focusEvidenceId: 'ev-focus',
  };
  const ids = selectEventEvidenceToReveal(event, [
    { id: 'ev-first', title: 'Pierwszy', unlockRound: 1, isRevealed: false, burned: false } as never,
    { id: 'ev-focus', title: 'Wskazany', unlockRound: 2, isRevealed: false, burned: false } as never,
    { id: 'ev-burned', title: 'Spalony', unlockRound: 1, isRevealed: false, burned: true } as never,
    { id: 'ev-locked', title: 'Zablokowany', unlockRound: 4, isRevealed: false, burned: false } as never,
    { id: 'ev-seen', title: 'Odtajniony', unlockRound: 1, isRevealed: true, burned: false } as never,
  ], 2);
  assert.deepEqual(ids, ['ev-focus', 'ev-first']);
});

test('third act is used for late investigation beats', () => {
  const event = generateCaseEvent('case-late', 5, 'multiplayer', {
    caseTitle: 'Pokój 404',
    theme: 'hotel',
    settingLabel: 'Grand Hotel',
    suspects: [],
    evidence: [],
  });
  assert.equal(event.actLabel, 'AKT III · DOMKNIĘCIE SPRAWY');
  assert.ok(event.kicker.startsWith('KSIĘGA HOTELU'));
});
