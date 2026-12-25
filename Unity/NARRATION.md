# Polish recorded narrator on Unity WebGL

The Vercel build uses authored scenario data and no paid hosted TTS. Narration remains visible as text when a recording is absent. Prepared Polish voice clips may be added using the Sound plugin after connecting it.

Place each audio clip and its exact original transcript side by side under `Assets/Resources/Narration/<caseId>/`. The client plays a clip only when its matching `_text.txt` is exactly the current text after trimming whitespace; this prevents old recordings from contradicting updated game content. Create `Assets/Resources/Narration/index.txt` once clips are supplied; it marks the bundled recording pack in Settings.

Cue names:
- `intro` — public case title + ". " + spark + " " + narration.
- `action/<scene.id>/<choice.id>` — exact consequence, played after the selected scene choice commits.
- `witness/<suspect.id>` — exact public witness response returned by the archive engine.
- `finale_win` / `finale_loss` — actual finale epilogue for the specified outcome.

Each cue is e.g. `intro.wav` and `intro_text.txt`. A missing or mismatched file is skipped; private roles and ballots are never narrated. The narrator volume is separate from effects. No text is sent to a paid TTS service on Vercel.

Export exact existing Polish lines for a selected case with `bunx --package=tsx@4.20.6 tsx scripts/export-unity-narration.ts <case-id>`. This emits text metadata only, not audio. Finale lines are spoiler-sensitive.

## Short office cue pack

If the selected case has no matching recording, optional common cues may be played for the actual public event:
- `Narration/Common/desk-open`: Akta na biurku. Zacznij od pierwszego tropu.
- `Narration/Common/interview-ready`: Świadek jest gotowy. Otwórz protokół, kiedy będziesz gotów.
- `Narration/Common/case-update`: Coś się zmieniło. Sprawdź najnowszą notatkę.
- `Narration/Common/report-ready`: Czas połączyć fakty. Werdykt należy do ciebie.

Each cue requires its exact accompanying text file, e.g. `desk-open_text.txt`. Common clips are labelled as dispatcher cues, never as full case narration; their exact text is displayed. Private envelopes, ballots and running timed interrogation rounds suppress playback.
