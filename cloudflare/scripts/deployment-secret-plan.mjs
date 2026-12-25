export async function planSecret({read, supplied, createKey}) {
  const valid = value => typeof value === "string" && value.trim().length >= 32 && !/^(replace_with_|ci-only|my_|changeme|secret|test)/i.test(value.trim());
  const info = await read("/workers/scripts/lobo-preview/secrets", undefined, true);
  if (info.status !== 404) {
    if (!Array.isArray(info.result)) throw new Error("Cannot verify Cloudflare secret bindings");
    if (info.result.some(x => x.name === "APP_SECRET" && x.type === "secret_text")) {
      return { mode: "preserve", secrets: {} };
    }
  }
  if (supplied) {
    if (!valid(supplied)) throw new Error("Repository APP_SECRET is invalid");
    return { mode: "supplied", secrets: { APP_SECRET: supplied.trim() } };
  }
  // An existing deployment may have sealed saves even if its database is empty.
  // Never create a replacement key for a previously deployed Worker.
  let found, complete = false;
  for (let page = 1; page <= 100; page++) {
    const list = await read("/workers/workers?per_page=100&page=" + page);
    if (!Array.isArray(list.result) || list.result.some(x => typeof x.name !== "string")) {
      throw new Error("Cannot verify Worker deployment history");
    }
    found = list.result.find(x => x.name === "lobo-preview");
    if (found || list.result.length < 100) { complete = true; break; }
  }
  if (!complete || (found && found.deployed_on !== null) || (!found && info.status !== 404)) {
    throw new Error("Existing Cloudflare deployment has no APP_SECRET. Restore the original key; never rotate it.");
  }
  const database = "/d1/database/145f7aa4-e1b6-4b0d-b44d-6c41555db569/query";
  const sql = "SELECT EXISTS(SELECT 1 FROM users UNION ALL SELECT 1 FROM player_stats UNION ALL SELECT 1 FROM solo_cases UNION ALL SELECT 1 FROM pass_play_archive) AS has_records";
  const data = await read(database, { sql });
  if (!Array.isArray(data.result) || data.result.length !== 1 || data.result[0].success !== true || data.result[0].results?.[0]?.has_records !== 0) {
    throw new Error("Cannot prove isolated D1 archive is empty. Restore original APP_SECRET.");
  }
  const key = createKey();
  if (!valid(key)) throw new Error("Generated key is invalid");
  return { mode: "initialize", secrets: { APP_SECRET: key } };
}
