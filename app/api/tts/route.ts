import { NextRequest, NextResponse } from 'next/server';
import { z } from 'zod';
import { enforceAiRateLimit } from '@/src/lib/rate-limit';
import { readBoundedJson } from '@/src/lib/http-guard';
import { NarratorStyleSchema, type NarratorStyle } from '@/src/types/game';

export const runtime = 'nodejs';
export const dynamic = 'force-dynamic';
export const maxDuration = 40;

const TtsRequestSchema = z.object({
  text: z.string().trim().min(1).max(2400),
  narrator: NarratorStyleSchema.default('noir'),
  rate: z.number().min(0.75).max(1.35).default(1),
});

const VOICE_PROFILES: Record<NarratorStyle, { voice: string; style: string }> = {
  noir: {
    voice: 'Alnilam',
    style: 'Niski, dojrzały głos narratora kryminalnego. Chłodny, opanowany i lekko mroczny. Wyraźna polska dykcja, naturalne akcentowanie, krótkie pauzy, bez przesadnej teatralności.',
  },
  kronikarz: {
    voice: 'Algenib',
    style: 'Lekko chropowaty, kąśliwy narrator z suchą ironią. Pewny siebie, inteligentnie złośliwy, z subtelnym rozbawieniem, ale bez kabaretowego przerysowania.',
  },
  przyrodniczy: {
    voice: 'Rasalgethi',
    style: 'Spokojny, dojrzały lektor filmu dokumentalnego. Ciepły, obserwacyjny, równy i precyzyjny. Buduje napięcie spokojem, nie podnosi niepotrzebnie głosu.',
  },
  reporter: {
    voice: 'Iapetus',
    style: 'Wyrazisty głos reportera wiadomości. Pewna artykulacja, dynamiczne wejście, kontrolowana pilność i tempo, jak w dobrym reportażu telewizyjnym.',
  },
  wujek: {
    voice: 'Gacrux',
    style: 'Dojrzały, niski i lekko szorstki głos. Bezpośredni, cyniczny, rozmowny i naturalny. Brzmi jak człowiek, nie jak lektor reklamowy.',
  },
};

function hasGeminiTtsKey(): boolean {
  const key = process.env.GEMINI_API_KEY?.trim();
  return Boolean(key && key !== 'MY_GEMINI_API_KEY' && key !== 'ci-build-placeholder');
}

function getTtsModel(): string {
  return process.env.GEMINI_TTS_MODEL?.trim() || 'gemini-3.8-flash-tts';
}

export async function GET() {
  return NextResponse.json(
    { available: hasGeminiTtsKey(), model: getTtsModel() },
    { headers: { 'Cache-Control': 'no-store, max-age=0' } }
  );
}

interface GeminiAudioPart {
  type?: string;
  data?: string;
}
interface GeminiAudioStep {
  type?: string;
  content?: GeminiAudioPart[];
}
interface GeminiTtsResponse {
  steps?: GeminiAudioStep[];
  output_audio?: { data?: string };
}

export async function POST(req: NextRequest) {
  if (!hasGeminiTtsKey()) {
    return NextResponse.json(
      { error: 'Lektor AI nie jest skonfigurowany na serwerze.' },
      { status: 503, headers: { 'Cache-Control': 'no-store' } }
    );
  }

  const rateLimitResponse = await enforceAiRateLimit(req);
  if (rateLimitResponse) return rateLimitResponse;

  const bodyResult = await readBoundedJson(req);
  if (!bodyResult.ok) return bodyResult.response;

  const parsed = TtsRequestSchema.safeParse(bodyResult.data);
  if (!parsed.success) {
    return NextResponse.json({ error: 'Nieprawidłowe dane syntezy mowy.' }, { status: 400 });
  }

  const { text, narrator, rate } = parsed.data;
  const profile = VOICE_PROFILES[narrator];
  const pace = rate <= 0.9
    ? 'Mów wolniej, spokojnie i z wyraźnymi pauzami.'
    : rate >= 1.15
      ? 'Mów żwawiej, ale nie połykaj końcówek ani sylab.'
      : 'Mów w naturalnym, równym tempie.';
  const style = 'Mów wyłącznie po polsku, z naturalną polską wymową i poprawnym akcentem. ' +
    profile.style + ' ' + pace +
    ' Odczytaj podany tekst dokładnie, bez parafrazowania, dopisywania słów i pomijania zdań.';

  try {
    const upstream = await fetch('https://generativelanguage.googleapis.com/v1beta/interactions', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'x-goog-api-key': process.env.GEMINI_API_KEY!.trim(),
      },
      cache: 'no-store',
      signal: AbortSignal.timeout(35000),
      body: JSON.stringify({
        model: getTtsModel(),
        input: [{
          type: 'user_input',
          content: [{
            type: 'text',
            text,
            annotations: [{
              type: 'speech_metadata',
              style,
            }],
          }],
        }],
        response_format: { type: 'audio' },
        generation_config: {
          speech_config: [{ voice: profile.voice }],
        },
      }),
    });

    if (upstream.status === 429) {
      return NextResponse.json(
        { error: 'Limit lektora AI został chwilowo osiągnięty.' },
        { status: 429, headers: { 'Cache-Control': 'no-store' } }
      );
    }
    if (!upstream.ok) {
      return NextResponse.json(
        { error: 'Gemini TTS chwilowo nie wygenerowało nagrania.' },
        { status: 502, headers: { 'Cache-Control': 'no-store' } }
      );
    }

    const payload = await upstream.json() as GeminiTtsResponse;
    let audioBase64 = payload.output_audio?.data;
    if (!audioBase64 && Array.isArray(payload.steps)) {
      for (let stepIndex = payload.steps.length - 1; stepIndex >= 0 && !audioBase64; stepIndex -= 1) {
        const step = payload.steps[stepIndex];
        if (step.type !== 'model_output' || !Array.isArray(step.content)) continue;
        for (const part of step.content) {
          if (part.type === 'audio' && typeof part.data === 'string') {
            audioBase64 = part.data;
            break;
          }
        }
      }
    }

    if (!audioBase64 || !/^[A-Za-z0-9+/]+={0,2}$/.test(audioBase64)) {
      return NextResponse.json(
        { error: 'Gemini TTS zwróciło pusty plik audio.' },
        { status: 502, headers: { 'Cache-Control': 'no-store' } }
      );
    }

    const audio = Buffer.from(audioBase64, 'base64');
    if (audio.byteLength < 1000) {
      return NextResponse.json(
        { error: 'Wygenerowane nagranie jest niekompletne.' },
        { status: 502, headers: { 'Cache-Control': 'no-store' } }
      );
    }

    return new Response(audio, {
      status: 200,
      headers: {
        'Content-Type': 'audio/wav',
        'Content-Length': String(audio.byteLength),
        'Cache-Control': 'private, no-store, max-age=0',
        'X-Content-Type-Options': 'nosniff',
      },
    });
  } catch {
    return NextResponse.json(
      { error: 'Przekroczono czas oczekiwania na lektora AI.' },
      { status: 504, headers: { 'Cache-Control': 'no-store' } }
    );
  }
}
