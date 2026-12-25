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
- `worker.ts` routes `/api/archive` to isolated D1, uses shared rate limits for deterministic game actions rather than external AI, and delegates non-game web routes to vinext.
- `cloudflare.config.ts` declares the isolated Worker, D1 binding, secret bindings, static assets, and observability.
- Branch CI downloads the immutable, verified Unity release from `67a3c110b58c3a9ae7d304a9d4e3127b9de729f5` for compatibility testing only. Main CI waits for the exact Main commit's release and verifies its SHA-256 and embedded commit stamp. The server-only game engine is bundled into the Worker, never exposed in public assets.
- HTTPS entry `/` and `/unity` redirect to `/unity/index.html`, preserving room query parameters. `/?client=web` remains a separate legacy web entry; the game API on this host uses deterministic archive scenarios and never generates paid AI or hosted TTS.
- `/api/health` declares encryption readiness only for a valid runtime `APP_SECRET`, and `aiGeneration:false`. Existing compatible sealed games use the unchanged key; nonmatching legacy saves remain on their original device.
- The built Worker is tested in an isolated Miniflare runtime with an ephemeral D1 database, a generated test-only key and external network blocked. The tests verify root redirect, exact Unity commit, Brotli-decoded WASM checksum, catalog, solo intro/witness/finale, leaderboard, and disabled paid TTS.
- `worker.ts` explicitly forwards `/unity/*` to the Workers Static Assets binding because those paths are configured to run Worker-first.
- `cloudflare.config.ts` and `vite.config.ts` were generated with the non-destructive vinext initializer. Existing Next.js scripts and Vercel deployment remain in place.
- The existing Next.js routes retain their original PostgreSQL and Node.js implementations for the old deployment. Cloudflare preview routes are handled by the Worker wrapper.
- Firebase remains the source of truth for rooms, membership, game state, and live multiplayer synchronization.
- Keep the existing `APP_SECRET` unchanged. Never put secrets in this directory, GitHub Actions logs, or client bundles.

## Unity asset caching

- Unity entry HTML and the build manifest remain no-store, so a new release is discovered on the next visit.
- Unity WebAssembly and data payloads that exceed the 25 MiB per-file static asset limit are stored as Brotli sidecars (`.wasm.br` / `.data.br`). The Worker preserves Unity's original URLs and returns `Content-Encoding: br` with the correct MIME type; the smoke test decompresses both and verifies their original manifest SHA-256 values.
- Assets under /unity/Build/ are cacheable for one year with public, max-age=31536000, immutable only when their ?v= value matches the commit in the live manifest.
- Missing version parameters retain no-store; stale or mixed-version requests receive HTTP 409 with no-store. This preserves the release-mixing guard while allowing browsers and edge caches to reuse verified, SHA-pinned player files.
- Brotli WASM and DATA responses use the same immutable policy only after the version check; unversioned payloads remain no-store, no-transform.

## Validation

CI checks the original Next.js build, vinext compatibility, TypeScript, unit tests, D1 migration schema, D1 archive API, Firebase token verification, AES-GCM compatibility, D1 rate limiting, and built Worker runtime smoke. Main deploys only the isolated `lobo-preview` Worker with the already-provisioned D1 database (no resource provisioning) after all checks pass and a matching Unity release exists. The live smoke checks the public manifest, health and catalog. Node/Miniflare tests do not prove full live multiplayer.

## Remaining migration gates

1. Configure the scoped `CLOUDFLARE_API_TOKEN` in GitHub. The workflow accepts the token alone or unambiguous pasted authorization command; ambiguous input and global keys are rejected without logging any credential. Deployment first checks only the names of remote secret bindings, and preserves an existing encrypted `APP_SECRET` without reading or replacing it. If missing, an existing stable GitHub `APP_SECRET` can be supplied. A new random key may be initialized only when the Worker has never been deployed and the isolated D1 archive is proven empty. Otherwise deployment fails closed until the original key is restored. No paid AI key is needed; secret values are never logged.
2. Merge only after branch runtime checks pass; Main builds its own WebGL release. CI waits for this release rather than publishing an older player.
3. Publish only the isolated `lobo-preview` Worker and verify the actual D1 binding and secret.
4. Test full online multiplayer across two authenticated clients separately, including private roles and invite links. Local tests do not prove complete online lifecycle.
5. Keep existing production records untouched; only consider migration after backup, data import validation, and rollback testing.

The preview must never deploy over the existing Vercel production project. No production data migration has been performed.
