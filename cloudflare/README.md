# LOBO Cloudflare preview

This directory contains isolated Cloudflare migration assets. It is not the production deployment.

- Target D1 database: `lobo-preview-eu` (EU jurisdiction).
- Migration `migrations/0001_archive.sql` creates the four archive/statistics tables matching the current PostgreSQL Drizzle schema.
- The migration is additive and intended for an empty preview database only.
- It does not import, alter, or delete production data.
- `src/archive.ts` implements D1 archive persistence, history, stats, leaderboard, and clearing.
- `src/archive-handler.ts` implements the authenticated archive API contract independently of a framework entrypoint.
- `src/firebase-auth.ts` verifies Firebase ID tokens with Workers Web Crypto (RS256), including issuer, audience, expiry, issue time, auth time, key ID, and signature checks.
- `src/crypto.ts` preserves the legacy AES-256-GCM wire format; compatibility tests verify old Node seals can be opened by Web Crypto and vice versa.
- The current Next.js routes still use their original PostgreSQL and Node.js paths. The D1 handler and Workers auth module are tested but are not yet wired into the live app.
- Firebase remains the source of truth for rooms, membership, game state, and live multiplayer synchronization.
- Keep the existing `APP_SECRET` unchanged. Never put secrets in this directory, GitHub Actions logs, or client bundles.

## Validation

The preview CI checks the existing app baseline, D1 migration schema, archive repository, archive HTTP handler, Firebase token verification, and AES-GCM wire compatibility. Node-based adapter tests are useful but do not replace runtime tests inside Workers.

## Remaining migration gates

1. Initialize vinext non-destructively and configure a dedicated preview Worker with the D1 binding.
2. Wire the D1 handler into the app's `/api/archive` route while preserving the original PostgreSQL route for existing deployments.
3. Replace remaining Node-only APIs in the routes needed for the Worker target; validate Gemini calls, rate limiting, and all required game endpoints.
4. Add Workers-runtime tests with real D1 bindings.
5. Deploy only to the isolated preview Worker and run end-to-end tests before considering any production migration.

Never deploy this preview to the existing production Worker or Vercel project. Do not migrate production records until backup, import validation, and rollback have been tested.
