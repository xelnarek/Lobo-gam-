import assert from 'node:assert/strict';
import test from 'node:test';
import { ActionSceneSchema } from '@/src/types/game';
import { ALL_FALLBACK_CASES, ensureSoloActionSceneDepth } from './fallback';

test('every solo-action fallback case is playable as six valid scenes', () => {
  assert.ok(ALL_FALLBACK_CASES.length > 0);

  for (const scenario of ALL_FALLBACK_CASES) {
    const scenes = ensureSoloActionSceneDepth(scenario);
    assert.equal(scenes.length, 6, `Wrong action-scene count in ${scenario.id}`);
    assert.equal(new Set(scenes.map((scene) => scene.id)).size, 6, `Duplicate scene IDs in ${scenario.id}`);

    for (const scene of scenes) {
      const parsed = ActionSceneSchema.safeParse(scene);
      assert.equal(
        parsed.success,
        true,
        `Invalid action scene in ${scenario.id} / ${scene.id}: ${JSON.stringify(parsed.success ? {} : parsed.error.issues)}`
      );
    }
  }
});
