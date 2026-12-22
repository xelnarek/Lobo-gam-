import { NextResponse } from 'next/server';
import {
  getConfiguredModel,
  getConfiguredProvider,
  hasGeminiKey,
  hasOpenAiKey,
} from '@/src/lib/gemini';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

export async function GET() {
  const geminiConfigured = hasGeminiKey();
  const openaiConfigured = hasOpenAiKey();
  const aiConfigured = geminiConfigured || openaiConfigured;
  const encryptionConfigured = Boolean(
    process.env.APP_SECRET?.trim() || aiConfigured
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
      aiConfigured,
      aiProvider: getConfiguredProvider(),
      geminiConfigured,
      openaiConfigured,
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
