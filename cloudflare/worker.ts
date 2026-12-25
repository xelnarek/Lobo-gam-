import handler from "vinext/server/fetch-handler";
import firebaseConfig from "../firebase-applet-config.json" with { type: "json" };
import { handleArchiveRequest } from "./src/archive-handler";
import { enforceAiRateLimitD1 } from "./src/rate-limit";
import { handleGameRequest, redirectUnityRequest } from "./src/game-handler";
import type { D1Database } from "./src/archive";

type HandlerEnv = Parameters<typeof handler.fetch>[1];
type HandlerContext = Parameters<typeof handler.fetch>[2];
type LoboWorkerEnv = HandlerEnv & { APP_SECRET?: string; DB: D1Database; ASSETS: { fetch(request: Request): Promise<Response> } };

export default {
  async fetch(request: Request, env: LoboWorkerEnv, ctx: HandlerContext): Promise<Response> {
    const url = new URL(request.url);
    const redirect=redirectUnityRequest(request);
    if(redirect)return redirect;
    // Unity WebGL is a static payload. Because the Worker runs first for
    // /unity/*, explicitly hand these requests to the Workers Static Assets binding.
    if (url.pathname === "/unity" || url.pathname.startsWith("/unity/")) {
      // The entry page and manifest stay fresh. Build assets are immutable only
      // after their URL SHA has been matched to the currently published manifest.
      let pinnedBuildAsset = false;
      if (url.pathname.startsWith("/unity/Build/") && url.searchParams.has("v")) {
        const stampUrl = new URL("/unity/unity-build.json", url);
        const stamp = await env.ASSETS.fetch(new Request(stampUrl));
        const version = stamp.ok ? await stamp.json() as { commit?: string } : {};
        if (url.searchParams.get("v") !== version.commit) {
          return new Response("Wersja gry zmieniła się. Odśwież stronę.", {
            status: 409, headers: { "Cache-Control": "no-store" },
          });
        }
        pinnedBuildAsset = true;
      }
      const assetCache = pinnedBuildAsset
        ? "public, max-age=31536000, immutable"
        : "no-store";
      // Unity WASM and DATA can exceed the 25 MiB per-file static asset limit.
      // CI stores oversized payloads as Brotli; preserve Unity's original URL
      // and serve them with browser-transparent decoding.
      const compressedContentType = url.pathname.endsWith(".wasm")
        ? "application/wasm"
        : url.pathname.endsWith(".data")
          ? "application/octet-stream"
          : null;
      if (compressedContentType) {
        const compressedUrl = new URL(request.url);
        compressedUrl.pathname += ".br";
        const compressedRequest = new Request(compressedUrl, request);
        const compressed = await env.ASSETS.fetch(compressedRequest);
        if (!compressed.ok) return compressed;
        const headers = new Headers(compressed.headers);
        headers.set("Content-Encoding", "br");
        headers.set("Content-Type", compressedContentType);
        headers.delete("Content-Length");
        headers.set("Cache-Control", pinnedBuildAsset ? "public, max-age=31536000, immutable" : "no-store, no-transform");
        headers.set("Vary","Accept-Encoding");
        // The asset is already Brotli-compressed. Do not have the Worker
        // interpret compressed bytes as an unencoded response body.
        return new Response(compressed.body, {
          status: compressed.status,
          statusText: compressed.statusText,
          headers,
          encodeBody: "manual",
        } as ResponseInit & { encodeBody: "manual" });
      }
      const asset = await env.ASSETS.fetch(request);
      const headers = new Headers(asset.headers);
      headers.set("Cache-Control", asset.ok ? assetCache : "no-store");
      return new Response(asset.body, { status: asset.status, statusText: asset.statusText, headers });
    }
    if (url.pathname === "/api/archive") {
      return handleArchiveRequest(request, {
        db: env.DB,
        projectId: firebaseConfig.projectId,
      });
    }
    // Unity's game API always uses curated archive cases: no outbound AI or
    // old Netlify gate. Legacy unmatched saves are preserved for explicit recovery.
    if(url.pathname.startsWith("/api/gm/") || url.pathname==="/api/health" || url.pathname==="/api/tts"){
      return handleGameRequest(request,{appSecret:env.APP_SECRET,rateLimit:r=>enforceAiRateLimitD1(env.DB,r)});
    }
    if(url.pathname.startsWith("/api/"))return Response.json({error:"Nieznana funkcja."},{status:404});
    return handler.fetch(request, env, ctx);
  },
};
