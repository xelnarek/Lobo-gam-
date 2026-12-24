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
      // The Unity WASM file exceeds the 25 MiB per-file static asset limit.
      // CI stores it as Brotli; preserve Unity's original URL and serve the
      // compressed payload with browser-transparent decoding.
      if (url.pathname.endsWith(".wasm")) {
        const compressedUrl = new URL(request.url);
        compressedUrl.pathname += ".br";
        const compressedRequest = new Request(compressedUrl, request);
        const compressed = await env.ASSETS.fetch(compressedRequest);
        if (!compressed.ok) return compressed;
        const headers = new Headers(compressed.headers);
        headers.set("Content-Encoding", "br");
        headers.set("Content-Type", "application/wasm");
        headers.delete("Content-Length");
        return new Response(compressed.body, {
          status: compressed.status,
          statusText: compressed.statusText,
          headers,
        });
      }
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
