import type { D1Database } from './archive';

const WINDOW_SECONDS = 60;
const MAX_REQUESTS_PER_WINDOW = 20;

async function addressHash(request: Request): Promise<string> {
  const address =
    request.headers.get('cf-connecting-ip')?.trim() ||
    request.headers.get('x-forwarded-for')?.split(',')[0]?.trim() ||
    'unknown';
  const digest = new Uint8Array(await crypto.subtle.digest(
    'SHA-256',
    new TextEncoder().encode(address)
  ));
  return Array.from(digest, (byte) => byte.toString(16).padStart(2, '0')).join('');
}

export async function enforceAiRateLimitD1(
  db: D1Database,
  request: Request,
  nowMs = Date.now()
): Promise<Response | null> {
  const nowSeconds = Math.floor(nowMs / 1000);
  const windowStart = Math.floor(nowSeconds / WINDOW_SECONDS) * WINDOW_SECONDS;
  const expiresAt = windowStart + WINDOW_SECONDS * 2;
  const key = `${await addressHash(request)}:${windowStart}`;

  try {
    await db.prepare('DELETE FROM rate_limit_buckets WHERE expires_at < ?')
      .bind(nowSeconds).run();
    const row = await db.prepare(`
      INSERT INTO rate_limit_buckets (bucket_key, count, expires_at)
      VALUES (?, 1, ?)
      ON CONFLICT(bucket_key) DO UPDATE SET
        count = rate_limit_buckets.count + 1,
        expires_at = excluded.expires_at
      RETURNING count
    `).bind(key, expiresAt).first<{ count: number }>();

    if (!row || !Number.isInteger(row.count)) {
      throw new Error('D1 did not return a rate-limit counter.');
    }
    if (row.count <= MAX_REQUESTS_PER_WINDOW) return null;

    const retryAfter = Math.max(1, windowStart + WINDOW_SECONDS - nowSeconds);
    return Response.json(
      { error: 'Zbyt wiele zapytań do generatora. Odczekaj chwilę i spróbuj ponownie.' },
      {
        status: 429,
        headers: {
          'Retry-After': String(retryAfter),
          'Cache-Control': 'no-store',
        },
      }
    );
  } catch (error) {
    console.error(JSON.stringify({
      message: 'D1 AI rate limit failed',
      error: error instanceof Error ? error.message : String(error),
    }));
    return Response.json(
      { error: 'Limit zapytań jest chwilowo niedostępny.' },
      { status: 503, headers: { 'Cache-Control': 'no-store' } }
    );
  }
}
