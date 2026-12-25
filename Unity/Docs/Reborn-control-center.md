# Unity control center

The supplied mobile screenshot shows a layout regression caused by stretching default UI Toolkit Toggle and Slider inputs into full-width, tall cards. Replace those controls rather than recolor them. Use compact native UI Toolkit tab navigation, switch buttons, stepper controls with numeric feedback and groups. No HTML settings menu or duplicate state.

Use the existing rendered 3D office alongside locally bundled Tabler icons (MIT). References: [Unity UI Toolkit custom controls](https://docs.unity3d.com/6000.0/Documentation/Manual/best-practice-guides/ui-toolkit-for-advanced-unity-developers/custom-controls.html), [Unity UI Discussion, Dragon Crashers](https://discussions.unity.com/t/the-ui-toolkit-sample-project-dragon-crashers-is-now-available-on-the-asset-store/893363?page=4), [Tabler source](https://github.com/tabler/tabler-icons), [MDN voiceschanged](https://developer.mozilla.org/en-US/docs/Web/API/SpeechSynthesis/voiceschanged_event). All icons are embedded and attribution pinned in Resources.

Local history reset is a separate, explicit confirmed action, preserving active story saves, preferences and online membership. Cloud history is optional and requires the existing authenticated flow and its own confirmation. No deletion occurs on update, startup or install.

Prefer local Polish voice. Discover voices asynchronously, cancel queued speech on privacy settings changes, reflect actual playback callbacks. Optional browser-provided network Polish voice must be opted into explicitly (may use network; no paid AI API). If the device has no Polish voice, explain this and keep subtitles available. No identity data or secret roles may be spoken. The test phrase verifies the actual device voice only when a player presses the test control.
