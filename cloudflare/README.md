# LOBO Cloudflare preview

This directory contains the first isolated Cloudflare migration assets.

- Target D1 database: `lobo-preview-eu` (EU jurisdiction).
- Migration `0001_archive.sql` creates the four archive/statistics tables matching the current PostgreSQL Drizzle schema.
- The migration is additive and intended for an empty preview database only.
- It does not import, alter, or delete production data.
- The current application still uses its existing PostgreSQL adapter. D1 is not wired into runtime until the archive repository is ported and tested.
- Keep the existing `APP_SECRET` unchanged when the encryption implementation is ported. Never put secrets in this directory or in client bundles.
- Firebase remains the source of truth for rooms, membership, game state, and live multiplayer synchronization.

Next gates:
1. Port archive repository to Drizzle D1 / SQLite and add integration tests.
2. Port rate limiting to a durable Cloudflare binding.
3. Validate Node crypto / Buffer usage with Workers compatibility.
4. Configure vinext + Workers assets, then build and test in preview.
5. Deploy only to the isolated preview Worker; do not touch current production.
