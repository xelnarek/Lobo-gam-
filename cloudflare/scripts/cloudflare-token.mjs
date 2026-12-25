// Normalize a token saved with the surrounding copy/paste command or whitespace.
// Never guess between distinct tokens and never accept a global API key.
export function normalizeCloudflareToken(raw) {
  const full = String(raw ?? "").trim();
  const valid = /^(?:cf(?:ut|at)_[A-Za-z0-9_-]{41,80}|[A-Za-z0-9_-]{40})$/;
  const unquote = value => value.replace(/^["'](.*)["']$/s, "$1").trim();
  const direct = unquote(full);
  if (valid.test(direct)) return direct;
  const candidates = new Set();
  for (const match of full.matchAll(/(?<![A-Za-z0-9_-])(cf(?:ut|at)_[A-Za-z0-9_-]{41,80})(?![A-Za-z0-9_-])/g)) {
    if (valid.test(match[1])) candidates.add(match[1]);
  }
  for (const match of full.matchAll(/(?:\bBearer\s+|\bCLOUDFLARE_API_TOKEN\s*[:=]\s*["']?)([A-Za-z0-9_-]+)(?![A-Za-z0-9_-])/gi)) {
    if (valid.test(match[1])) candidates.add(match[1]);
  }
  if (candidates.size !== 1) throw new Error("CLOUDFLARE_API_TOKEN must contain one scoped API token. Replace the GitHub secret with the token alone.");
  return [...candidates][0];
}
