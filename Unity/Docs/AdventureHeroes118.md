# Adventure 3D – heroes, fitted coat and mixed-breed silhouette (#118)

The original rigged CC0 Grab3D models and texture attribution in ASSET_CREDITS apply.
The revision is local bind-space geometry and original UV-atlas maintenance; no new
download, license, runtime asset or material slot. Both atlases remain 1024 × 1024 with
unchanged Unity import settings, mipmaps, and existing explicit material binding.
The public model names and the original animations, skeletons, inverse bind matrices,
animation channels, body topology and UV coordinates are unchanged.

- **Asia:** a modest 9.5% torso waist adjustment and a fitted rather than broad open coat.
  Rest hem width 0.559 → 0.492 m; side depth 0.416 → 0.368 m. Belt enclosing width
  0.523 → 0.333 m. The old belt/upper tail had accidentally sampled as much as 100%
  arm/forearm influence; those coat vertices now follow hips/spine/thighs as appropriate.
  A malformed lower-left button vertex 26 cm behind its neighbors was moved to the local
  front surface and its button normals rebuilt. Original body weights, UVs and indices,
  head/hair, distal arms/hands, legs below the coat and soles remain byte-identical.
- **Kluska:** narrower mid-waist 0.207 → 0.191 m, subtle belly lift (~0.026 m) and genuinely
  bent lateral ear geometry (selected tip sample mean falls ~0.030 m). Paw contact,
  muzzle, tail anchor, overall height/length, all vertex weights and the five clips stay
  the same. The same black/tan pattern is kept, with a modest warm midtone and tan lift.
- Both textures receive a 3-pixel UV island gutter. Only unused atlas pixels are padded
  (Joanna 232,185; Kluska 175,258), reducing mip bleed. The dog color adjustment is
  applied only to painted texels. JPEG source files grow about 315 KiB; the imported
  texture dimensions and formats are unchanged, so there is no new runtime texture page.

## Evidence

Blender 4.3.2 imported the exact before/after GLBs and sampled every existing clip at
five distinct phases (35 paired poses). Every sampled ground-contact minimum was
identical. On the tailored panels, belt and lapels the number of edges stretching
more than 1.8× rest length across the tested run phases fell from 71 to 0; maximum
5.62× to 1.64×. Walk: 5 to 0; maximum 2.35× to 1.34×. Kluska retains the prior
maximum edge stretch on all five clips; the counts of edges above 1.8× are essentially
unchanged (eat +2, run −1, walk −3, idle/wag unchanged). This is not a retargeted canine
motion system. Numerical checks against the original glTF found zero new/reversed
triangle orientations and zero degenerate triangles in bind pose.
The paired renders use actual imported texture and skin deformation at the same
camera and clip pose; they are not mockups. Some source scan seams remain and are not
invented-away. The final in-game ground adaptation, imported shader rendering and
mobile FPS still require Unity WebGL build/smoke.

The reproducible source-only tool `Unity/Tools/refine_hero_models.py` expects original
#117 asset SHA-256 values and refuses to reapply a deformation. Node's existing
`verify-joanna-coat.mjs` now guards preserved UV/weights/indices, exact rig buffers and
metadata, untouched body landmarks, coat open hem/fit, valid normals, and the dog
mesh contract.
