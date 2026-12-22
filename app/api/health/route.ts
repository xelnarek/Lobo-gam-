import { NextResponse } from 'next/server';
import {
  getConfiguredModel,
  getConfiguredProvider,
  hasGeminiKey,
  hasOpenAiKey,
} from '@/src/lib/gemini';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';

const REQUIRED_FIREBASE_ENV = [
  'NEXT_PUBLIC_FIREBASE_API_KEY',
  'NEXT_PUBLIC_FIREBASE_AUTH_DOMAIN',
  'NEXT_PUBLIC_FIREBASE_PROJECT_ID',
  'NEXT_PUBLIC_FIREBASE_APP_ID',
  'NEXT_PUBLIC_FIREBASE_DATABASE_ID',
] as const;

export async function GET() {
  const geminiConfigured = hasGeminiKey();
  const openaiConfigured = hasOpenAiKey();
  const aiConfigured = geminiConfigured || openaiConfigured;
  const encryptionConfigured = Boolean(
    process.env.APP_SECRET?.trim() || aiConfigured
  );
  const missingFirebaseVariables = REQUIRED_FIREBASE_ENV.filter(
    (key) => !process.env[key]?.trim()
  );
  const firebaseConfigured = missingFirebaseVariables.length === 0;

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
      multiplayerAvailable: firebaseConfigured,
      missingFirebaseVariables,
      model: getConfiguredModel(),
    },
    {
      status: encryptionConfigured ? 200 : 503,
      headers: { 'Cache-Control': 'no-store, max-age=0' },
    }
  );
}
