# Field investigation 3D Implementation Plan

**Goal:** Add a playable 3D evidence reconstruction for Solo noir.

**Architecture:** Portable rules over the existing evidence state; Unity partial class draws field scene, routes input and delegates reveal to the shared existing action path. UI remains touch/keyboard accessible. No changes to server scoring.

**Tech Stack:** Unity UI Toolkit/C#, .NET regression suite, WebGL.
**Spec:** docs/superpowers/specs/2026-12-25-field-investigation-3d-design.md

1. Test pure field rules: eligible mode, locked/burned/available/collected evidence, no actions, deterministic six-slot pages, humor with no case facts. Implement in LoboFieldRules.cs and include in C# smoke suite.
2. Build procedural field reconstruction with explicit markers associated with existing evidence IDs, close exits and paging; use only existing textures/material support. Integrate with LoboUnityShell, LoboDesk, LoboStudio and the existing reveal method.
3. Test that actual runtime uses same reveal path, field input ignores UI/privacy, compact camera layout, no fabricated evidence, cleanup and reduced motion.
4. Verify local C# and structure, then real Unity WebGL build in branch CI before merge and Cloudflare publication.
