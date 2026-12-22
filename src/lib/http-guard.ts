import { NextRequest, NextResponse } from 'next/server';

export const MAX_BODY_BYTES = 64 * 1024;

export async function readBoundedJson(
  req: NextRequest
): Promise<{ ok: true; data: unknown } | { ok: false; response: NextResponse }> {
  const lenHeader = req.headers.get('content-length');
  if (lenHeader && Number(lenHeader) > MAX_BODY_BYTES) {
    return {
      ok: false,
      response: NextResponse.json(
        { error: 'Przekroczono limit rozmiaru żądania (64 KB).' },
        { status: 413 }
      ),
    };
  }

  const rawText = await req.text();
  if (Buffer.byteLength(rawText, 'utf8') > MAX_BODY_BYTES) {
    return {
      ok: false,
      response: NextResponse.json(
        { error: 'Przekroczono limit rozmiaru żądania (64 KB).' },
        { status: 413 }
      ),
    };
  }

  try {
    return { ok: true, data: JSON.parse(rawText) };
  } catch {
    return {
      ok: false,
      response: NextResponse.json({ error: 'Nieprawidłowy JSON.' }, { status: 400 }),
    };
  }
}

export function sanitizePlayerText(raw: string, maxLen: number): string {
  return raw
    .replace(/[<>]/g, '')
    .replace(/\s+/g, ' ')
    .trim()
    .slice(0, maxLen);
}
