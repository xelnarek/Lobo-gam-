# LOBO Reborn — Stage 1: Studio B and corridor

Approved direction: improve the playable Unity case before migrating the other archive modes. Keep the existing Cloudflare deployment and save schema. No paid services.

## Play loop
- Studio contains recorder and medical kit. Corridor contains torch and clock. The player chooses a location and camera follows the actual 3D space.
- Four different investigations: tune the recording, open a packet and select the mismatched invoice, sweep the lamp across a physical marker, inspect the clock mechanism. Evidence is not secured until the relevant investigation yields a finding and the player records it. Old photos remain valid in existing saves.
- Maintain the existing rescue vs server tradeoff; the resulting witness and ending depend on actual documented facts. No tab-only shortcut to a new spatial finding.
- Use authored, lightweight physical scenery and existing licensed models; keep interactive clues visually indicated without exposing an answer before the inspection.
- Unified dark-blue/gold HUD with location navigation, unobtrusive progress and legible touch controls.

## Implementation sequence
1. Test the evidence gate and zone restrictions in C#; then implement and test all four investigations and both endings, including old saves.
2. Bind the actual Unity room geometry/cameras, zone navigation and unique tool interaction UI to the domain methods.
3. Run core/hosting/structure and genuine WebGL build with a browser startup check. Merge only passing PRs and confirm exact Cloudflare release.
4. Extend the approach to other cases and finish broader menu, campaign, multiplayer and mode changes in subsequent independently verified batches. This stage does not claim full mode parity.
