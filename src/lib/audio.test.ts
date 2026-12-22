import assert from 'node:assert/strict';
import test from 'node:test';
import { splitSpeechText } from './audio';

test('splitSpeechText preserves sentence boundaries and empty input', () => {
  assert.deepEqual(splitSpeechText(''), []);
  assert.deepEqual(splitSpeechText('   '), []);
  assert.deepEqual(splitSpeechText('Pierwsze zdanie. Drugie zdanie! Trzecie?'), [
    'Pierwsze zdanie.',
    'Drugie zdanie!',
    'Trzecie?',
  ]);
});

test('splitSpeechText normalizes whitespace and keeps every word', () => {
  const input = '  Pierwsze   zdanie.\\nDrugie\\tzdanie!  ';
  assert.deepEqual(splitSpeechText(input), ['Pierwsze zdanie.', 'Drugie zdanie!']);
});

test('splitSpeechText chunks long narration at readable boundaries', () => {
  const sentence = ('To jest bardzo ważny fragment akt, który trzeba przeczytać wyraźnie, bez urywania wyrazów. ').repeat(8).trim();
  const chunks = splitSpeechText(sentence, 110);
  assert.ok(chunks.length > 2);
  assert.ok(chunks.every((chunk) => chunk.length <= 110));
  assert.equal(chunks.join(' ').replace(/\\s+/g, ' '), sentence.replace(/\\s+/g, ' '));
});
