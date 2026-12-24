# LOBO Cloudflare preview

This directory contains isolated Cloudflare migration assets. It is not the production deployment.

- Target D1 database: `lobo-preview-eu` (EU jurisdiction; Cloudflare reports Warsaw as the serving colo).
- Migration `migrations/0001_archive.sql` creates the four archive/statistics tables matching the current PostgreSQL Drizzle schema.
- Migration `migrations/0002_rate_limit.sql` adds a shared D1 counter table for AI endpoint rate limiting.
- Both migrations are applied to the empty preview database. No production records were imported, changed, or deleted.
- `src/archive.ts` implements D1 archive persistence, history, stats, leaderboard, and clearing. Solo-case writes and stat increments use a single D1 batch transaction.
- `src/archive-handler.ts` implements the authenticated archive API contract independently of a framework entrypoint.
- `src/firebase-auth.ts` verifies Firebase ID tokens with Workers Web Crypto (RS256), including issuer, audience, expiry, issue time, auth time, key ID, and signature checks. Google signing keys are cached according to their cache headers and refreshed on unknown key IDs.
- `src/crypto.ts` preserves the legacy AES-256-GCM wire format; compatibility tests verify old Node seals can be opened by Web Crypto and vice versa.
- `src/rate-limit.ts` implements per-IP, fixed-window D1 rate limiting for the AI generation and TTS endpoints.
- `worker.ts` routes `/api/archive` to D1, applies shared rate limits to AI/TTS routes, and delegates other requests to vinext.
- `cloudflare.config.ts` declares the isolated Worker, D1 binding, secret bindings, static assets, and observability.
- Preview CI downloads the immutable Unity WebGL release for source commit `67a3c110b58c3a9ae7d304a9d4e3127b9de729f5`, verifies its SHA-256 and embedded commit stamp, and copies only the player into `public/unity`. The server-only archive engine is never copied into public assets.
- `worker.ts` explicitly forwards `/unity/*` to the Workers Static Assets binding because those paths are configured to run Worker-first.
- `cloudflare.config.ts` and `vite.config.ts` were generated with the non-destructive vinext initializer. Existing Next.js scripts and Vercel deployment remain in place.
- The existing Next.js routes retain their original PostgreSQL and Node.js implementations for the old deployment. Cloudflare preview routes are handled by the Worker wrapper.
- Firebase remains the source of truth for rooms, membership, game state, and live multiplayer synchronization.
- Keep the existing `APP_SECRET` unchanged. Never put secrets in this directory, GitHub Actions logs, or client bundles.

## Validation

Preview CI checks the original Next.js build, vinext compatibility, TypeScript, unit tests, D1 migration schema, D1 archive API, Firebase token verification, AES-GCM wire compatibility, D1 rate limiting, and the vinext Worker build/preview smoke test. Node-based adapter tests do not replace runtime validation against the deployed Worker and real bindings.

## Remaining migration gates

1. Configure the preview Worker secrets (`APP_SECRET`, `GEMINI_API_KEY`; optionally `OPENAI_API_KEY`) without changing their production counterparts.
2. Finish the vinext Worker build and local preview smoke test; resolve any Worker-runtime gaps in the game API routes.
3. Deploy only the isolated `lobo-preview` Worker and verify the actual D1 binding and secrets.
4. Test game creation, all solo modes, Pass & Play, multiplayer, sealed player secrets, Gemini fallback/TTS, archive, and rate limiting end to end.
5. Only consider migration after backup, data import validation, and rollback testing.

The preview must never deploy over the existing Vercel production project. No production data migration has been performed.
