import assert from 'node:assert/strict';
import test from 'node:test';
import { sealJson as legacySealJson, unsealJson as legacyUnsealJson } from '../../src/lib/crypto';
import {
  CryptoConfigError,
  sealJson as webSealJson,
  unsealJson as webUnsealJson,
} from './crypto';

const secret = 'compatibility-test-secret-not-production';
const config = { appSecret: secret, isProduction: true };
const aad = 'solution:solo:game-compat-01';
const payload = {
  gameId: 'game-compat-01',
  culpritName: 'Jan Kowalski',
  motive: 'Zemsta',
  details: 'Zażółć gęślą jaźń — Unicode and JSON compatibility.',
};

test('Web Crypto decrypts existing Node AES-256-GCM seals byte-for-byte compatibly', async () => {
  process.env.APP_SECRET = secret;
  const legacyBlob = legacySealJson(payload, aad);
  assert.deepEqual(await webUnsealJson(legacyBlob, aad, config), payload);
});

test('legacy Node crypto decrypts new Web Crypto seals without changing the wire format', async () => {
  process.env.APP_SECRET = secret;
  const webBlob = await webSealJson(payload, aad, config);
  assert.deepEqual(legacyUnsealJson(webBlob, aad), payload);
  assert.equal(webBlob.split('.').length, 3);
});

test('Web Crypto rejects tampering, altered AAD and malformed base64url', async () => {
  const blob = await webSealJson(payload, aad, config);
  await assert.rejects(() => webUnsealJson(blob, 'solution:other:game-compat-01', config));
  await assert.rejects(() => webUnsealJson(blob + 'x', aad, config));
  await assert.rejects(() => webUnsealJson('***.***.***', aad, config));
});

test('production encryption requires the stable APP_SECRET and ignores Gemini fallback', async () => {
  assert.throws(
    () => new (CryptoConfigError as new (message: string) => Error)('test'),
    Error
  );
  await assert.rejects(
    () => webSealJson(payload, aad, { geminiKey: 'not-an-app-secret', isProduction: true }),
    CryptoConfigError
  );
});
