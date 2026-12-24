import { ALL_FALLBACK_CASES } from './fallback';

/** Deliberate allowlist: no answers, plan, secrets, or suspect labels. */
export function getPublicScenarioCatalog() {
  return ALL_FALLBACK_CASES.map(c=>({id:c.id,theme:c.theme,title:c.title,spark:c.spark,settingLabel:c.settingLabel}));
}
