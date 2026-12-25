#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
root="$(git rev-parse --show-toplevel)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
cp firebase.json "$root/firestore.rules" "$tmp"
# Production has a canonical public-room field allowlist. Reproduce the observed
# rejection of invented Unity-only fields in the isolated emulator, without
# deploying or changing any production security rule.
python3 - "$tmp/firestore.rules" <<'PYRULES'
from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text();old='      allow update: if isHost(code);';assert s.count(old)==1
fields=['phase','gameId','caseId','caseTitle','spark','narration','settingLabel','solutionBlob','suspects','evidence','duelQuestions','twists','activeTwist','finale','round','tension','voteRound','tieBreakerCandidates','fallbackUsed','updatedAt','roundEndsAt','pausedRemainingMs']
s=s.replace(old,old[:-1]+' && request.resource.data.diff(resource.data).affectedKeys().hasOnly(['+', '.join("'"+x+"'" for x in fields)+']);');p.write_text(s)
PYRULES
export LOBO_ROOMS_DIR="$PWD"
cd "$tmp"
CI=1 FIREBASE_CLI_DISABLE_UPDATE_CHECK=true "${LOBO_FIREBASE_BIN:-$root/node_modules/.bin/firebase}" emulators:exec --project demo-lobo --only auth,firestore 'dotnet run --project "$LOBO_ROOMS_DIR/Rooms.csproj"'
