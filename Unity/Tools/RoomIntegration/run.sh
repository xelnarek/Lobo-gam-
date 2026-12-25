#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
root="$(git rev-parse --show-toplevel)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
cp firebase.json "$root/firestore.rules" "$tmp"
export LOBO_ROOMS_DIR="$PWD"
cd "$tmp"
CI=1 FIREBASE_CLI_DISABLE_UPDATE_CHECK=true "${LOBO_FIREBASE_BIN:-$root/node_modules/.bin/firebase}" emulators:exec --project demo-lobo --only auth,firestore 'dotnet run --project "$LOBO_ROOMS_DIR/Rooms.csproj"'
