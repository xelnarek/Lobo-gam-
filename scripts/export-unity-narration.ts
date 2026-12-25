/**
 * Export the exact existing Polish game lines for a recording session, not audio.
 * Usage: bunx --package=tsx@4.20.6 tsx scripts/export-unity-narration.ts case-custom-01
 * Finale lines contain spoilers: do not expose this output in the player or public UI.
 */
import { ALL_FALLBACK_CASES } from '../src/lib/fallback';

const selected = process.argv[2];
if (!selected) {
  console.error('Select an exact caseId from the LOBO archive catalog.');
  process.exitCode = 1;
} else {
  const c = ALL_FALLBACK_CASES.find(entry => entry.id === selected);
  if (!c) {
    console.error('Unknown caseId.');
    process.exitCode = 1;
  } else {
    const lines: { cue: string; resource: string; text: string }[] = [];
    function add(cue: string, text: string) {
      if (text.trim()) lines.push({cue, resource: 'Narration/' + c!.id + '/' + cue, text: text.trim()});
    }
    add('intro', c.title + '. ' + c.spark + ' ' + c.narration);
    for (const scene of c.actionScenes) for (const choice of scene.choices)
      add('action/' + scene.id + '/' + choice.id, choice.consequence);
    for (const witness of c.suspects)
      add('witness/' + witness.id, [witness.testimony, witness.alibi].filter(Boolean).join(' ').slice(0,320));
    add('finale_win', 'Sprawa zamknięta. ' + c.plan.culpritName + '. ' + c.plan.contradiction);
    add('finale_loss', 'Sprawa nierozwiązana. ' + c.plan.culpritName + '. ' + c.plan.contradiction);
    if (new Set(lines.map(line=>line.resource)).size !== lines.length) throw Error('Duplicate narration cue');
    console.log(JSON.stringify({caseId:c.id,language:'pl-PL',lines},null,2));
  }
}
