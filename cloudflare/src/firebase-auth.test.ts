import assert from 'node:assert/strict';
import { generateKeyPairSync, sign } from 'node:crypto';
import test from 'node:test';
import { verifyFirebaseIdToken } from './firebase-auth';

const projectId = 'lobo-test-project';
const now = 1_800_000_000;
const { privateKey, publicKey } = generateKeyPairSync('rsa', {
  modulusLength: 2048,
  publicKeyEncoding: { type: 'spki', format: 'pem' },
  privateKeyEncoding: { type: 'pkcs8', format: 'pem' },
});
const jwk = {
  ...(await import('node:crypto')).createPublicKey(publicKey).export({ format: 'jwk' }),
  kid: 'test-key-1',
  alg: 'RS256',
  use: 'sig',
} as JsonWebKey & { kid: string };

function b64url(value: string | Buffer): string {
  return Buffer.from(value).toString('base64url');
}

function makeToken(overrides: Record<string, unknown> = {}) {
  const header = b64url(JSON.stringify({ alg: 'RS256', typ: 'JWT', kid: 'test-key-1' }));
  const payload = b64url(JSON.stringify({
    iss: `https://securetoken.google.com/${projectId}`,
    aud: projectId,
    exp: now + 3600,
    iat: now - 60,
    auth_time: now - 120,
    sub: 'firebase-user-123',
    email: 'detective@example.com',
    name: 'Detektyw',
    ...overrides,
  }));
  const input = `${header}.${payload}`;
  const signature = sign('RSA-SHA256', Buffer.from(input), privateKey).toString('base64url');
  return `${input}.${signature}`;
}

test('verifies a valid Firebase RS256 token and returns only verified identity fields', async () => {
  const result = await verifyFirebaseIdToken(`Bearer ${makeToken()}`, {
    projectId, nowSeconds: now, jwks: [jwk],
  });
  assert.equal(result.ok, true);
  if (result.ok) {
    assert.deepEqual(result.user, {
      uid: 'firebase-user-123', email: 'detective@example.com', name: 'Detektyw',
    });
  }
});

test('rejects invalid issuer, audience, expired token and missing auth_time', async () => {
  for (const claims of [
    { iss: 'https://attacker.example' },
    { aud: 'another-project' },
    { exp: now },
    { auth_time: undefined },
  ]) {
    const result = await verifyFirebaseIdToken(`Bearer ${makeToken(claims)}`, {
      projectId, nowSeconds: now, jwks: [jwk],
    });
    assert.equal(result.ok, false);
    if (!result.ok) assert.equal(result.status, 401);
  }
});

test('rejects invalid signatures, unknown key IDs, malformed tokens and absent bearer auth', async () => {
  const valid = makeToken();
  const [header, payload, signature] = valid.split('.');
  const invalidSignature = `${header}.${payload}.${b64url('not-a-signature')}`;
  const [validHeader, validPayload] = valid.split('.');
  const unknownKeyHeader = b64url(JSON.stringify({ alg: 'RS256', typ: 'JWT', kid: 'other-key' }));
  const unknownKeyInput = `${unknownKeyHeader}.${validPayload}`;
  const badKid = `${unknownKeyInput}.${sign('RSA-SHA256', Buffer.from(unknownKeyInput), privateKey).toString('base64url')}`;
  const cases: Array<{ authorization: string | null; keys: JsonWebKey[] }> = [
    { authorization: `Bearer ${invalidSignature}`, keys: [jwk] },
    { authorization: `Bearer ${badKid}`, keys: [jwk] },
    { authorization: 'Bearer a.b.c', keys: [jwk] },
    { authorization: null, keys: [jwk] },
  ];
  for (const { authorization, keys } of cases) {
    const result = await verifyFirebaseIdToken(authorization, {
      projectId, nowSeconds: now, jwks: keys,
    });
    assert.equal(result.ok, false);
  }
});

test('reports missing project configuration and unavailable Google JWK service', async () => {
  const missing = await verifyFirebaseIdToken(`Bearer ${makeToken()}`, {
    projectId: '', nowSeconds: now, jwks: [jwk],
  });
  assert.deepEqual(missing, {
    ok: false, status: 503, error: 'Firebase project ID is not configured.',
  });
  const unavailable = await verifyFirebaseIdToken(`Bearer ${makeToken()}`, {
    projectId, nowSeconds: now,
    fetcher: async () => new Response('unavailable', { status: 503 }),
  });
  assert.equal(unavailable.ok, false);
  if (!unavailable.ok) assert.equal(unavailable.status, 503);
});
