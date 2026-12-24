import {
  DecryptedLeakPayloadSchema,
  PlayerSecretPayloadSchema,
  SolutionPayloadSchema,
  type DecryptedLeakPayload,
  type PlayerSecretPayload,
  type SolutionPayload,
} from '@/src/types/game';

const KEY_SUFFIX = ':gm-seal-v1';
const IV_BYTES = 12;
const TAG_BYTES = 16;

export interface CryptoConfig {
  appSecret?: string;
  geminiKey?: string;
  isProduction?: boolean;
}

export class CryptoConfigError extends Error {
  readonly status = 500;
  constructor(message: string) {
    super(message);
    this.name = 'CryptoConfigError';
  }
}

function sourceKey(config: CryptoConfig): string {
  const appSecret = config.appSecret?.trim();
  const geminiKey = config.geminiKey?.trim();
  if (config.isProduction && !appSecret) {
    throw new CryptoConfigError('W środowisku produkcyjnym wymagany jest stały APP_SECRET.');
  }
  const source = appSecret || (
    !config.isProduction && geminiKey && geminiKey !== 'MY_GEMINI_API_KEY' ? geminiKey : ''
  );
  if (!source) {
    throw new CryptoConfigError('Brak konfiguracji klucza szyfrowania. Ustaw APP_SECRET na serwerze.');
  }
  return source + KEY_SUFFIX;
}

async function deriveKey(config: CryptoConfig, usage: KeyUsage[]): Promise<CryptoKey> {
  const material = new TextEncoder().encode(sourceKey(config));
  const digest = await crypto.subtle.digest('SHA-256', material);
  return crypto.subtle.importKey('raw', digest, { name: 'AES-GCM' }, false, usage);
}

type KeyUsage = 'encrypt' | 'decrypt';

function encodeBase64Url(bytes: Uint8Array): string {
  let binary = '';
  for (let offset = 0; offset < bytes.length; offset += 0x8000) {
    binary += String.fromCharCode(...bytes.subarray(offset, offset + 0x8000));
  }
  return btoa(binary).replace(/=/g, '').replace(/[+]/g, '-').replace(/[/]/g, '_');
}

function decodeBase64Url(value: string): Uint8Array {
  if (!/^[A-Za-z0-9_-]+$/.test(value)) throw new Error('Nieprawidłowy format base64url.');
  const base64 = value.replace(/-/g, '+').replace(/_/g, '/');
  const padded = base64 + '='.repeat((4 - base64.length % 4) % 4);
  const binary = atob(padded);
  const bytes = Uint8Array.from(binary, (char) => char.charCodeAt(0));
  if (encodeBase64Url(bytes) !== value) throw new Error('Wykryto modyfikację zaszyfrowanych akt.');
  return bytes;
}

export function solutionAad(roomOrSolo: string, gameId: string): string {
  return `solution:${roomOrSolo}:${gameId}`;
}

export function secretAad(roomCode: string, gameId: string, uid: string): string {
  return `secret:${roomCode}:${gameId}:${uid}`;
}

export function leakAad(roomCode: string, gameId: string, uid: string, round: number): string {
  return `leak:${roomCode}:${gameId}:${uid}:${round}`;
}

/**
 * Preserves the legacy Node AES-256-GCM wire format exactly:
 * base64url(iv).base64url(tag).base64url(ciphertext)
 * Web Crypto returns ciphertext+tag, so the tag is split before encoding.
 */
export async function sealJson(data: unknown, aad: string, config: CryptoConfig): Promise<string> {
  if (!aad) throw new Error('Wymagany kontekst AAD.');
  const key = await deriveKey(config, ['encrypt']);
  const iv = crypto.getRandomValues(new Uint8Array(IV_BYTES));
  const plaintext = new TextEncoder().encode(JSON.stringify(data));
  const combined = new Uint8Array(await crypto.subtle.encrypt(
    { name: 'AES-GCM', iv, additionalData: new TextEncoder().encode(aad), tagLength: 128 },
    key,
    plaintext
  ));
  if (combined.length <= TAG_BYTES) throw new Error('Nie udało się utworzyć pieczęci kryptograficznej.');
  const ciphertext = combined.subarray(0, combined.length - TAG_BYTES);
  const tag = combined.subarray(combined.length - TAG_BYTES);
  return [encodeBase64Url(iv), encodeBase64Url(tag), encodeBase64Url(ciphertext)].join('.');
}

export async function unsealJson(blob: string, aad: string, config: CryptoConfig): Promise<unknown> {
  if (!aad) throw new Error('Wymagany kontekst AAD.');
  const parts = blob.split('.');
  if (parts.length !== 3) throw new Error('Nieprawidłowy format zaszyfrowanych akt.');
  const [ivPart, tagPart, dataPart] = parts;
  const iv = decodeBase64Url(ivPart);
  const tag = decodeBase64Url(tagPart);
  const ciphertext = decodeBase64Url(dataPart);
  if (iv.length !== IV_BYTES || tag.length !== TAG_BYTES || ciphertext.length === 0) {
    throw new Error('Uszkodzona pieczęć kryptograficzna.');
  }
  const combined = new Uint8Array(ciphertext.length + tag.length);
  combined.set(ciphertext);
  combined.set(tag, ciphertext.length);
  const key = await deriveKey(config, ['decrypt']);
  const plaintext = await crypto.subtle.decrypt(
    {
      name: 'AES-GCM',
      iv: iv.buffer as ArrayBuffer,
      additionalData: new TextEncoder().encode(aad).buffer as ArrayBuffer,
      tagLength: 128,
    },
    key,
    combined.buffer as ArrayBuffer
  );
  return JSON.parse(new TextDecoder().decode(plaintext));
}

export async function sealSolution(
  solution: SolutionPayload, roomOrSolo: string, config: CryptoConfig
): Promise<string> {
  const valid = SolutionPayloadSchema.parse(solution);
  return sealJson(valid, solutionAad(roomOrSolo, valid.gameId), config);
}

export async function unsealSolution(
  blob: string, roomOrSolo: string, gameId: string, config: CryptoConfig
): Promise<SolutionPayload> {
  const raw = await unsealJson(blob, solutionAad(roomOrSolo, gameId), config);
  const parsed = SolutionPayloadSchema.parse(raw);
  if (parsed.gameId !== gameId) throw new Error('Niezgodny identyfikator partii w rozwiązaniu.');
  return parsed;
}

export async function sealPlayerSecret(
  secret: PlayerSecretPayload, roomCode: string, config: CryptoConfig
): Promise<string> {
  const valid = PlayerSecretPayloadSchema.parse(secret);
  return sealJson(valid, secretAad(roomCode, valid.gameId, valid.uid), config);
}

export async function unsealPlayerSecret(
  blob: string, roomCode: string, gameId: string, requesterUid: string, config: CryptoConfig
): Promise<PlayerSecretPayload> {
  const raw = await unsealJson(blob, secretAad(roomCode, gameId, requesterUid), config);
  const parsed = PlayerSecretPayloadSchema.parse(raw);
  if (parsed.uid !== requesterUid || parsed.gameId !== gameId) {
    throw new Error('Brak uprawnień do odszyfrowania cudzych akt.');
  }
  return parsed;
}

export async function sealLeak(
  leak: DecryptedLeakPayload, roomCode: string, config: CryptoConfig
): Promise<string> {
  const valid = DecryptedLeakPayloadSchema.parse(leak);
  return sealJson(valid, leakAad(roomCode, valid.gameId, valid.uid, valid.round), config);
}

export async function unsealLeak(
  blob: string, roomCode: string, gameId: string, requesterUid: string, round: number,
  config: CryptoConfig
): Promise<DecryptedLeakPayload> {
  const raw = await unsealJson(blob, leakAad(roomCode, gameId, requesterUid, round), config);
  const parsed = DecryptedLeakPayloadSchema.parse(raw);
  if (parsed.uid !== requesterUid || parsed.gameId !== gameId || parsed.round !== round) {
    throw new Error('Brak uprawnień do odszyfrowania tego przecieku.');
  }
  return parsed;
}
