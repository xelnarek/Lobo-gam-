import handler from "vinext/server/fetch-handler";
import firebaseConfig from "../firebase-applet-config.json" with { type: "json" };
import { handleArchiveRequest } from "./src/archive-handler";
import { enforceAiRateLimitD1 } from "./src/rate-limit";
import type { D1Database } from "./src/archive";

type HandlerEnv = Parameters<typeof handler.fetch>[1];
type HandlerContext = Parameters<typeof handler.fetch>[2];
type LoboWorkerEnv = HandlerEnv & { DB: D1Database; ASSETS: { fetch(request: Request): Promise<Response> } };

const AI_RATE_LIMIT_PATHS = new Set([
  "/api/gm/intro",
  "/api/gm/finale",
  "/api/gm/portrait",
  "/api/gm/twist",
  "/api/tts",
]);

export default {
  async fetch(request: Request, env: LoboWorkerEnv, ctx: HandlerContext): Promise<Response> {
    const url = new URL(request.url);
    // Unity WebGL is a static payload. Because the Worker runs first for
    // /unity/*, explicitly hand these requests to the Workers Static Assets binding.
    if (url.pathname === "/unity" || url.pathname.startsWith("/unity/")) {
      return env.ASSETS.fetch(request);
    }
    if (url.pathname === "/api/archive") {
      return handleArchiveRequest(request, {
        db: env.DB,
        projectId: firebaseConfig.projectId,
      });
    }
    if (AI_RATE_LIMIT_PATHS.has(url.pathname)) {
      const rateLimitResponse = await enforceAiRateLimitD1(env.DB, request);
      if (rateLimitResponse) return rateLimitResponse;
    }
    return handler.fetch(request, env, ctx);
  },
};
