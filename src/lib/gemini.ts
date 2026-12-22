import { GoogleGenAI } from '@google/genai';
import type { z } from 'zod';
import { extractJson } from './rules';

export const DEFAULT_GEMINI_MODEL = 'gemini-helium';

export function getConfiguredModel(): string {
  const envModel = process.env.GEMINI_MODEL?.trim();
  return envModel && envModel.length > 0 ? envModel : DEFAULT_GEMINI_MODEL;
}

export function hasGeminiKey(): boolean {
  const key = process.env.GEMINI_API_KEY?.trim();
  return Boolean(key && key !== 'MY_GEMINI_API_KEY');
}

function getClient(): GoogleGenAI | null {
  if (!hasGeminiKey()) return null;
  return new GoogleGenAI({
    apiKey: process.env.GEMINI_API_KEY,
    httpOptions: { headers: { 'User-Agent': 'aistudio-build' } },
  });
}

function supportsTemperature(model: string): boolean {
  const lower = model.toLowerCase();
  if (lower.includes('helium') || lower.startsWith('gemini-4')) {
    return false;
  }
  return true;
}

function getErrorStatus(err: unknown): number | undefined {
  if (typeof err === 'object' && err !== null) {
    const rec = err as Record<string, unknown>;
    if (typeof rec.status === 'number') return rec.status;
    if (typeof rec.code === 'number') return rec.code;
  }
  const msg = err instanceof Error ? err.message : String(err);
  if (/\b429\b/.test(msg) || /RESOURCE_EXHAUSTED|quota/i.test(msg)) return 429;
  if (/\b503\b/.test(msg)) return 503;
  if (/\b500\b/.test(msg)) return 500;
  return undefined;
}

function extractInteractionText(interaction: unknown): string {
  if (!interaction || typeof interaction !== 'object') return '';
  const rec = interaction as Record<string, unknown>;
  if (Array.isArray(rec.outputs)) {
    const texts: string[] = [];
    for (const out of rec.outputs) {
      if (out && typeof out === 'object' && (out as Record<string, unknown>).type === 'text') {
        const t = (out as Record<string, unknown>).text;
        if (typeof t === 'string') texts.push(t);
      }
    }
    if (texts.length > 0) return texts.join('\n');
  }
  if (typeof rec.text === 'string') return rec.text;
  return '';
}

export interface GeminiStructuredResult<T> {
  ok: true;
  data: T;
  model: string;
}

export interface GeminiStructuredError {
  ok: false;
  reason: string;
  rateLimited?: boolean;
}

export async function callGeminiStructured<T>(params: {
  systemInstruction: string;
  userPrompt: string;
  jsonSchema: Record<string, unknown>;
  zodSchema: z.ZodType<T>;
  temperature?: number;
  timeoutMs?: number;
  postValidate?: (data: T) => { valid: boolean; errors: string[] };
}): Promise<GeminiStructuredResult<T> | GeminiStructuredError> {
  const client = getClient();
  if (!client) {
    return { ok: false, reason: 'Brak klucza GEMINI_API_KEY po stronie serwera.' };
  }

  const model = getConfiguredModel();
  const timeoutMs = params.timeoutMs ?? 19000;
  const maxAttempts = 2; // max 1 retry for 500/503, bad JSON, or validator failure; ZERO retry on 429

  for (let attempt = 1; attempt <= maxAttempts; attempt++) {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), timeoutMs);

    try {
      const generationConfig: Record<string, unknown> = {};
      if (typeof params.temperature === 'number' && supportsTemperature(model)) {
        generationConfig.temperature = params.temperature;
      }

      const interaction = await client.interactions.create(
        {
          model,
          system_instruction: params.systemInstruction,
          input: params.userPrompt,
          store: false,
          response_format: {
            type: 'text',
            mime_type: 'application/json',
            schema: params.jsonSchema,
          } as never,
          ...(Object.keys(generationConfig).length > 0 ? { generation_config: generationConfig } : {}),
        },
        { signal: controller.signal }
      );

      clearTimeout(timer);
      const rawText = extractInteractionText(interaction);
      if (!rawText) {
        if (attempt < maxAttempts) continue;
        return { ok: false, reason: 'Pusta odpowiedź modelu.' };
      }

      const cleaned = extractJson(rawText);
      let parsedJson: unknown;
      try {
        parsedJson = JSON.parse(cleaned);
      } catch {
        if (attempt < maxAttempts) continue;
        return { ok: false, reason: 'Model zwrócił uszkodzony JSON.' };
      }

      const validated = params.zodSchema.safeParse(parsedJson);
      if (!validated.success) {
        if (attempt < maxAttempts) continue;
        return { ok: false, reason: 'Odpowiedź modelu nie przeszła walidacji kontraktu.' };
      }

      if (params.postValidate) {
        const logicCheck = params.postValidate(validated.data);
        if (!logicCheck.valid) {
          if (attempt < maxAttempts) continue;
          return { ok: false, reason: logicCheck.errors[0] || 'Walidacja dedukcyjna nie powiodła się.' };
        }
      }

      return { ok: true, data: validated.data, model };
    } catch (err) {
      clearTimeout(timer);
      const status = getErrorStatus(err);
      if (status === 429) {
        // ZERO retry on 429 — immediate fallback!
        return { ok: false, reason: 'Limit zapytań API (429).', rateLimited: true };
      }
      const isRetryable = status === 500 || status === 503 || (err instanceof Error && err.name === 'AbortError');
      if (isRetryable && attempt < maxAttempts) {
        await new Promise((r) => setTimeout(r, 350));
        continue;
      }
      return {
        ok: false,
        reason: err instanceof Error ? err.message.slice(0, 120) : 'Błąd połączenia z modelem.',
      };
    }
  }

  return { ok: false, reason: 'Nie udało się uzyskać poprawnej odpowiedzi.' };
}
