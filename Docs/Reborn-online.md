# Reborn multiplayer verification and session renewal

The existing native Unity REST room transport received a reproducible .NET integration project and CI against a local Firebase emulator, using the existing Firestore rules and dummy accounts only. Coverage includes membership, reconnect with the same anonymous UID, private envelopes and ballots, late spectator restrictions and a synchronized finale. No production records are created and this does not assert live Firestore rules have already been deployed.

Firebase ID tokens have a limited lifetime; when the current room session approaches expiry, Unity uses the official [Secure Token REST exchange](https://firebase.google.com/docs/reference/rest/auth#section-refresh-token), verifies the returned UID is unchanged and keeps refresh credentials in memory only. A failed refresh never substitutes another identity or resets a player's role. Existing valid-session reconnection behavior is preserved. A full browser restart with lost in-memory session remains a separate limitation.

The expanded emulator test initially reproduced a real HTTP 400 at finale publication. Round, live twist, evidence and finale writes now share an atomic commit with the document update timestamp in the JSON precondition, matching the existing working start/vote transaction. A stale round cannot overwrite a newer room revision.
