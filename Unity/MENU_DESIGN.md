# LOBO Unity — Command Center Menu Design

## Product direction
A cinematic detective command center built natively with Unity UI Toolkit over the existing 3D noir office. The office remains the scene, not a flat background image. The menu should feel like an investigator's operational desk: restrained, tactile, legible, and responsive. It must not become a generic neon dashboard.

## Visual system
- Base: near-black graphite, deep ink, walnut, worn paper and muted steel.
- Accent: the active case world's palette, with restrained brass/amber for primary actions and red reserved for evidence / critical alerts.
- Typography: condensed uppercase labels for navigation metadata; clear readable body text for all actions and descriptions.
- Surfaces: layered dossier cards, fine borders, stamped status labels, paper/cloth texture at low opacity.
- Motion: short reveal and focus transitions, subtle camera drift, lamp pulse and floating dust. Reduced-motion mode removes flicker, drift and decorative movement.
- No full-screen opaque panel. Preserve the 3D office and keep the active desk / evidence board visible.
- All controls are real UI Toolkit controls; keyboard, mouse, touch and WebGL pointer input share the same actions.

## Main navigation
Six stable top-level sections. Preserve the existing IDs and callbacks:
1. GRAJ — launch and resume.
2. SCENARIUSZE — worlds, catalogue and case selection.
3. KAMPANIA — chapter progression and achievements.
4. ONLINE — room creation, joining, roster and phase.
5. PROFIL — local record, history and cloud archive.
6. OPCJE — narration, sound, graphics, accessibility and system status.

## Section map and segments

### GRAJ
- Resume saved case (only when a valid local save exists).
- Mode selector: Solo śledcze, Solo akcja, Przesłuchanie, Pass & Play.
- Current world and selected scenario summary.
- Pass & Play roster editor (2–8 seats), vote timer and sabotage rule.
- Difficulty / intensity and narrator summary.
- Primary CTA: Otwórz akta. Disable while busy; show a clear progress state.

### SCENARIUSZE
- World browser: all 13 worlds, active palette, world artwork and tagline.
- Scenario archive: curated cases, pagination, world filter and selected-case state.
- Random case / selected case controls.
- Custom location field only for the custom world.
- Clear return-to-GRAJ action.

### KAMPANIA
- Current act and progression.
- Rank, wins, streak and case count.
- Achievements: locked / unlocked states.
- Recent chapter results and next objective.
- Do not invent unlocks or progress; render only saved data.

### ONLINE
- Create room / join by code.
- Room code, host state, roster and player count.
- Mode availability and player-count requirements.
- Clear labels for features not yet fully ported to native Unity; provide the legacy web route where applicable.
- Never imply remote mode parity when the server/rules do not support it.

### PROFIL
- Local investigator record and best score.
- Recent case history and campaign summary.
- Cloud archive / ranking connection state.
- Loading, empty, offline and error states must be distinct.

### OPCJE
- Graphics: Automatic, Performance, Cinematic.
- Narration: narrator, Polish voice, volume, rate, captions-only.
- Audio: master / effects and ambience.
- Accessibility: reduced motion and flicker.
- Pass & Play: vote timer and optional mechanics.
- System: API health / Firebase / archive status, with booleans only; never expose keys.

## Interaction rules
- A top-level tab is always visible; its selected state is unmistakable.
- Each section gets a compact contextual sub-navigation or section index when it has multiple segments. Sub-navigation scrolls to the segment; it does not duplicate controls.
- Primary action appears once per view and has the strongest contrast.
- Destructive actions require confirmation.
- Preserve scroll position when changing a local selection.
- All selected values survive rebuilds and are persisted where the current system already persists them.
- No decorative button without a real callback.
- Do not make disabled or not-yet-ported features look clickable.

## Responsive behavior
- Desktop / wide: top command rail, split composition with 3D office visible and a focused content column, compact segment rail.
- Tablet: two-row navigation if necessary; cards reflow to two columns.
- Phone: compact horizontally scrollable top-level tabs or bottom navigation, one-column cards, minimum 44 px hit targets, no tiny text, no horizontal overflow.
- WebGL: avoid expensive blur, large real-time shadows and continuous layout animations. Respect existing quality profile and reduced-motion preference.

## Implementation constraints
- Keep the existing LoboUnityShell and server authority for AI generation, sealed answers, scoring, Firebase and archive.
- Do not change gameplay rules, mode IDs, endpoint contracts, Firestore rules, secrets or save format as part of the menu redesign.
- Keep the legacy web client available for modes not yet fully ported to Unity.
- Validate C# compilation, UI Toolkit layout at desktop and mobile widths, and the Unity WebGL build before merging to main.
