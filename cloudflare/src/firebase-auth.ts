export interface FirebaseClaims {
  iss: string;
  aud: string;
  exp: number;
  iat: number;
  auth_time: number;
  sub: string;
  email?: string;
  name?: string;
  [claim: string]: unknown;
}

export type FirebaseAuthResult =
  | { ok: true; user: { uid: string; email: string | null; name: string | null }; claims: FirebaseClaims }
  | { ok: false; status: 401 | 503; error: string };

export interface FirebaseAuthOptions {
  projectId: string;
  fetcher?: typeof fetch;
  nowSeconds?: number;
  jwks?: JsonWebKey[];
}

const JWKS_URL =
  'https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com';

let jwksCache: { keys: JsonWebKey[]; expiresAt: number } | null = null;

function jwksTtl(response: Response): number {
  const match = response.headers.get('cache-control')?.match(/max-age=(\\d+)/i);
  const seconds = match ? Math.max(60, Math.min(86_400, Number(match[1]))) : 3600;
  return seconds * 1000;
}

function decodeBase64Url(value: string): Uint8Array {
  if (!/^[A-Za-z0-9_-]+$/.test(value)) throw new Error('Invalid base64url');
  const base64 = value.replace(/-/g, '+').replace(/_/g, '/');
  const binary = atob(base64 + '='.repeat((4 - base64.length % 4) % 4));
  return Uint8Array.from(binary, (char) => char.charCodeAt(0));
}

function decodeJsonPart<T>(value: string): T {
  return JSON.parse(new TextDecoder().decode(decodeBase64Url(value))) as T;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

async function loadJwks(fetcher: typeof fetch, forceRefresh = false): Promise<JsonWebKey[]> {
  if (!forceRefresh && jwksCache && jwksCache.expiresAt > Date.now()) {
    return jwksCache.keys;
  }
  const response = await fetcher(JWKS_URL, { headers: { Accept: 'application/json' } });
  if (!response.ok) throw new Error('Google JWK endpoint unavailable');
  const payload: unknown = await response.json();
  if (!isRecord(payload) || !Array.isArray(payload.keys) || payload.keys.length === 0) {
    throw new Error('Google returned an invalid JWK set');
  }
  const keys = payload.keys.filter((key): key is JsonWebKey => isRecord(key) && key.kty === 'RSA');
  if (keys.length === 0) throw new Error('Google returned no RSA signing keys');
  jwksCache = { keys, expiresAt: Date.now() + jwksTtl(response) };
  return keys;
}

export async function verifyFirebaseIdToken(
  authorization: string | null,
  options: FirebaseAuthOptions
): Promise<FirebaseAuthResult> {
  if (!options.projectId.trim()) {
    return { ok: false, status: 503, error: 'Firebase project ID is not configured.' };
  }
  if (!authorization?.startsWith('Bearer ')) {
    return { ok: false, status: 401, error: 'Bearer token is required.' };
  }
  const token = authorization.slice(7).trim();
  if (!token || token.length > 8192) {
    return { ok: false, status: 401, error: 'Invalid token length.' };
  }
  const parts = token.split('.');
  if (parts.length !== 3) return { ok: false, status: 401, error: 'Malformed JWT.' };

  let header: unknown;
  let claims: unknown;
  let signature: Uint8Array;
  try {
    header = decodeJsonPart(parts[0]);
    claims = decodeJsonPart(parts[1]);
    signature = decodeBase64Url(parts[2]);
  } catch {
    return { ok: false, status: 401, error: 'Malformed JWT encoding.' };
  }
  if (!isRecord(header) || header.alg !== 'RS256' || typeof header.kid !== 'string') {
    return { ok: false, status: 401, error: 'Unsupported JWT signing algorithm.' };
  }
  if (!isRecord(claims)) return { ok: false, status: 401, error: 'Malformed JWT claims.' };

  const now = options.nowSeconds ?? Math.floor(Date.now() / 1000);
  const projectId = options.projectId.trim();
  if (
    claims.iss !== `https://securetoken.google.com/${projectId}` ||
    claims.aud !== projectId ||
    typeof claims.sub !== 'string' || claims.sub.length === 0 || claims.sub.length > 128 ||
    typeof claims.exp !== 'number' || claims.exp <= now ||
    typeof claims.iat !== 'number' || claims.iat > now + 60 || claims.iat <= 0 ||
    typeof claims.auth_time !== 'number' || claims.auth_time > now + 60 || claims.auth_time <= 0
  ) {
    return { ok: false, status: 401, error: 'Invalid or expired Firebase claims.' };
  }

  const fetcher = options.fetcher ?? fetch;
  let jwks: JsonWebKey[];
  try {
    jwks = options.jwks ?? await loadJwks(fetcher);
  } catch {
    return { ok: false, status: 503, error: 'Unable to retrieve Firebase signing keys.' };
  }
  let jwk = jwks.find((key) => (key as JsonWebKey & { kid?: string }).kid === header.kid);
  if (!jwk && !options.jwks) {
    try {
      jwks = await loadJwks(fetcher, true);
      jwk = jwks.find((key) => (key as JsonWebKey & { kid?: string }).kid === header.kid);
    } catch {
      return { ok: false, status: 503, error: 'Unable to refresh Firebase signing keys.' };
    }
  }
  if (!jwk) return { ok: false, status: 401, error: 'Unknown Firebase signing key.' };

  try {
    const key = await crypto.subtle.importKey(
      'jwk',
      jwk,
      { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' },
      false,
      ['verify']
    );
    const signingInput = new TextEncoder().encode(`${parts[0]}.${parts[1]}`);
    const valid = await crypto.subtle.verify(
      'RSASSA-PKCS1-v1_5',
      key,
      signature.buffer.slice(signature.byteOffset, signature.byteOffset + signature.byteLength) as ArrayBuffer,
      signingInput
    );
    if (!valid) return { ok: false, status: 401, error: 'Invalid Firebase token signature.' };
  } catch {
    return { ok: false, status: 401, error: 'Unable to verify Firebase token signature.' };
  }

  const verified = claims as unknown as FirebaseClaims;
  return {
    ok: true,
    user: {
      uid: verified.sub,
      email: typeof verified.email === 'string' ? verified.email : null,
      name: typeof verified.name === 'string' ? verified.name : null,
    },
    claims: verified,
  };
}
