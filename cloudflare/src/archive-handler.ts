import { z } from 'zod';
import {
  clearUserArchiveFromD1,
  getLeaderboardFromD1,
  getUserArchiveFromD1,
  recordPassPlayInD1,
  recordSoloCaseInD1,
  type D1Database,
  type ArchiveUserInput,
} from './archive';
import {
  verifyFirebaseIdToken,
  type FirebaseAuthResult,
} from './firebase-auth';

const SaveArchiveBodySchema = z.discriminatedUnion('kind', [
  z.object({
    kind: z.literal('solo'),
    gameId: z.string().trim().min(1).max(80),
    title: z.string().trim().min(1).max(120),
    theme: z.string().trim().min(1).max(40),
    mode: z.string().trim().min(1).max(40),
    won: z.boolean(),
    score: z.number().int().min(0).max(5000),
    maxScore: z.number().int().min(1).max(5000).default(300),
    rankTitle: z.string().trim().min(1).max(80),
    culpritName: z.string().trim().max(80).default(''),
    motive: z.string().trim().max(180).default(''),
    method: z.string().trim().max(180).default(''),
  }),
  z.object({
    kind: z.literal('pass_play'),
    gameId: z.string().trim().min(1).max(80),
    title: z.string().trim().min(1).max(120),
    theme: z.string().trim().min(1).max(40),
    playerCount: z.number().int().min(2).max(8),
    modeVariant: z.enum(['saboteur', 'coop_npc']).default('coop_npc'),
    won: z.boolean(),
    culpritName: z.string().trim().max(80).default(''),
  }),
]);

export interface ArchiveRouteOptions {
  db: D1Database;
  projectId: string;
  verify?: (authorization: string | null, projectId: string) => Promise<FirebaseAuthResult>;
}

function json(data: unknown, status = 200): Response {
  return Response.json(data, {
    status,
    headers: { 'Cache-Control': 'no-store' },
  });
}

async function authorize(
  request: Request,
  options: ArchiveRouteOptions
): Promise<{ ok: true; user: ArchiveUserInput } | { ok: false; response: Response }> {
  const result = await (options.verify ?? ((authorization, projectId) =>
    verifyFirebaseIdToken(authorization, { projectId })))(
      request.headers.get('authorization'),
      options.projectId
    );
  if (!result.ok) {
    return { ok: false, response: json({ error: result.error }, result.status) };
  }
  return {
    ok: true,
    user: {
      uid: result.user.uid,
      email: result.user.email,
      displayName: result.user.name,
    },
  };
}

export async function handleArchiveRequest(
  request: Request,
  options: ArchiveRouteOptions
): Promise<Response> {
  const url = new URL(request.url);
  if (request.method === 'GET' && url.searchParams.get('scope') === 'leaderboard') {
    try {
      return json({ leaderboard: await getLeaderboardFromD1(options.db, 10) });
    } catch {
      return json({ error: 'Ranking jest chwilowo niedostępny.' }, 503);
    }
  }

  const auth = await authorize(request, options);
  if (!auth.ok) return auth.response;

  if (request.method === 'GET') {
    try {
      const [archive, leaderboard] = await Promise.all([
        getUserArchiveFromD1(options.db, auth.user.uid),
        getLeaderboardFromD1(options.db, 10),
      ]);
      return json({ ...archive, leaderboard });
    } catch {
      return json({ error: 'Nie udało się pobrać archiwum.' }, 503);
    }
  }

  if (request.method === 'POST') {
    const declaredLength = Number(request.headers.get('content-length') ?? 0);
    if (declaredLength > 32_768) return json({ error: 'Dane archiwum są zbyt duże.' }, 413);
    let body: unknown;
    try {
      const raw = await request.text();
      if (new TextEncoder().encode(raw).byteLength > 32_768) {
        return json({ error: 'Dane archiwum są zbyt duże.' }, 413);
      }
      body = JSON.parse(raw);
    } catch {
      return json({ error: 'Nieprawidłowy JSON.' }, 400);
    }
    const parsed = SaveArchiveBodySchema.safeParse(body);
    if (!parsed.success) return json({ error: 'Nieprawidłowe dane archiwum.' }, 400);
    try {
      if (parsed.data.kind === 'solo') {
        return json({ ok: true, ...(await recordSoloCaseInD1(options.db, auth.user, parsed.data)) });
      }
      return json({ ok: true, ...(await recordPassPlayInD1(options.db, auth.user, parsed.data)) });
    } catch {
      return json({ error: 'Nie udało się zapisać wpisu.' }, 503);
    }
  }

  if (request.method === 'DELETE') {
    try {
      return json({ ok: true, ...(await clearUserArchiveFromD1(options.db, auth.user.uid)) });
    } catch {
      return json({ error: 'Nie udało się wyczyścić archiwum.' }, 503);
    }
  }

  return json({ error: 'Method not allowed.' }, 405);
}
