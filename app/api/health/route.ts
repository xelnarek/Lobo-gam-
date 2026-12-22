import { NextResponse } from 'next/server';
import { hasGeminiKey, getConfiguredModel } from '@/src/lib/gemini';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function GET() {
  const geminiConfigured = hasGeminiKey();
  const encryptionConfigured = Boolean(
    process.env.APP_SECRET?.trim() || geminiConfigured
  );
  const firebaseConfigured = Boolean(
    process.env.NEXT_PUBLIC_FIREBASE_API_KEY?.trim() &&
    process.env.NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN?.trim() &&
    process.env.NEXT_PUBLIC_FIREBASE_PROJECT_ID?.trim() &&
    process.env.NEXT_PUBLIC_FIREBASE_APP_ID?.trim()
  );

  return NextResponse.json(
    {
      ok: encryptionConfigured,
      service: 'lobo-api',
      geminiConfigured,
      encryptionConfigured,
      firebaseConfigured,
      model: getConfiguredModel(),
    },
    {
      status: encryptionConfigured ? 200 : 503,
      headers: { 'Cache-Control': 'no-store, max-age=0' },
    }
  );
}
