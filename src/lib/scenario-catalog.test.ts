import assert from 'node:assert/strict';
import test from 'node:test';
import { getPublicScenarioCatalog } from './scenario-catalog';
import { ALL_FALLBACK_CASES, buildFallbackIntro } from './fallback';
import { FALLBACK_CASES_UNITY } from './fallback-cases-unity';
import { ActionSceneSchema, DeductionPlanSchema, EvidenceCardSchema, GameSettingsSchema, InterrogationRoundFullSchema, NpcSuspectSchema, PublicDuelQuestionSchema } from '../types/game';
import { validateMystery } from './deduction-validator';

test('public catalog includes every curated case but no answer data',()=>{
  const entries=getPublicScenarioCatalog();
  assert.ok(entries.length >= 30);
  assert.equal(new Set(entries.map(c=>c.id)).size,entries.length);
  for(const entry of entries) assert.deepEqual(Object.keys(entry).sort(),['id','settingLabel','spark','theme','title']);
});
test('Unity chronicles are distinct, typed and satisfy mystery validation',()=>{
  assert.equal(FALLBACK_CASES_UNITY.length,6);
  for(const bp of FALLBACK_CASES_UNITY){
    DeductionPlanSchema.parse(bp.plan);
    bp.evidence.forEach(x=>EvidenceCardSchema.parse(x));bp.suspects.forEach(x=>NpcSuspectSchema.parse(x));
    bp.actionScenes.forEach(x=>ActionSceneSchema.parse(x));bp.interrogationRounds.forEach(x=>InterrogationRoundFullSchema.parse(x)); bp.duelQuestions.forEach(x=>PublicDuelQuestionSchema.parse(x));
    assert.equal(validateMystery({caseTitle:bp.title,narration:bp.narration,plan:bp.plan,suspects:bp.suspects,evidence:bp.evidence,interrogationRounds:bp.interrogationRounds}).valid,true,bp.id);
  }
});
test('preset selection rejects a different theme and does not silently substitute',()=>{
  const bp=ALL_FALLBACK_CASES.find(c=>c.id==='unity-radio')!;
  assert.throws(()=>buildFallbackIntro({settings:GameSettingsSchema.parse({theme:'hotel'}),players:[],presetId:bp.id}),/scenariusza/);
});
