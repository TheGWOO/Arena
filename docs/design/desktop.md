## Unattended rendering

Team decision (2026-12-21), following the owner’s report of focus loss and black flashes.
Run automated checks without a display. For the few visual samples that need a real GPU, use a temporary, non-input Win32 desktop. Zero desktop switches, no mode changes, no playback through the user speakers, a separate profile. Verify the destination before rendering, and verify that the process window belongs to that desktop. If isolation is unavailable, skip the visual pass with an explicit error. Never retry by hiding a window on the interactive desktop. Leave deliberate player launches unchanged.
