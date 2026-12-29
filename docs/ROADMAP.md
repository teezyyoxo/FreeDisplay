# Roadmap — FreeDisplay

> Created 2026-03-02. The goal is a free macOS menu bar app that can replace BetterDisplay for display management.
> See `docs/roadmap/phase-N.md` for implementation details.

## Windows distribution

- [x] Ship the brightness preview as a portable x64 ZIP with a SHA-256 checksum and its own Windows prerelease tag.
- [ ] For the first stable Windows release, offer a directly downloadable `FreeDisplay-Setup.exe` as the primary download. Keep a separate portable ZIP and publish checksums for both.
- [ ] Evaluate Inno Setup for per-user installation without elevation, a Start menu shortcut, optional startup at sign-in, launch after setup and uninstall through Windows Settings.
- [ ] Test clean installs, upgrades that preserve existing preferences and removal of the sign-in entry. Verify the published downloads and refresh screenshots in both the README and release notes.

## Archived phases (0–17)

- Phase 0: Project setup ✅
- Phase 1: Display detection and menu UI ✅
- Phase 2: Brightness control (DDC and built-in displays) ✅
- Phase 3: Resolution management and HiDPI ✅
- Phase 4: Display rotation and arrangement ✅
- Phase 5: Color management ✅
- Phase 6: Image adjustments ✅
- Phase 7: Advanced display management ✅
- Phase 8: Display mirroring ✅
- Phase 9: Screen streaming and picture-in-picture ✅
- Phase 10: Virtual displays ✅
- Phase 11: Configuration protection and auto brightness ✅
- Phase 12: Final polish and release ✅
- Phase 13: Critical bug fixes ✅
- Phase 14: Performance and stutter fixes ✅
- Phase 15: Interaction polish ✅
- Phase 16: Comprehensive bug fixes ✅
- Phase 17: Targeted fixes for DDC, HiDPI, and notch management ✅

## Phase 18: Stability improvements ✅
> Details in `docs/roadmap/phase-18.md`.

### Task 1: Share timeout protection for blocking CoreGraphics calls
- [x] Extract VirtualDisplayService's `runWithTimeout` into a shared utility.
- [x] Wrap MirrorService's `enableMirror` and `disableMirror` in timeout protection.
- [x] Wrap ArrangementService's `setPosition` in timeout protection.
- [x] Give ResolutionService's `applyModeSync` a 10-second timeout.

### Task 2: Rearrange displays automatically after reconfiguration
- [x] Register `CGDisplayRegisterReconfigurationCallback`.
- [x] Call `arrangeExternalAboveBuiltin()` 500 ms after reconfiguration completes.
- [x] Debounce callbacks within the 500 ms window.

### Task 3: Restore HiDPI after sleep and wake
- [x] Check active HiDPI sessions on wake and recreate any missing virtual displays.
- [x] Restore in this order: create → apply settings → wait 500 ms → mirror → set display mode → arrange.
- [x] Store HiDPI state in UserDefaults under `fd.hiDPI.activePhysicalIDs`.

### Task 4: Error recovery and user feedback
- [x] Show menu bar status when a CoreGraphics call times out.
- [x] Prompt the user to enable HiDPI again if recovery fails.
- [x] Disable HiDPI and notify the user after three consecutive failures.

## Phase 19: Display presets ✅
> Details in `docs/roadmap/phase-19.md`.

### Task 1: Preset data model
- [x] Create `Models/DisplayPreset.swift`.
- [x] Create `Services/PresetService.swift` to load, save, and apply presets.
- [x] Store presets at `~/Library/Application Support/FreeDisplay/presets.json`.

### Task 2: Default presets
- [x] In HiDPI Mode, enable virtual HiDPI, select 1920×1080, and arrange the displays.
- [x] In Native Mode, disable virtual HiDPI, restore the native resolution, and arrange the displays.
- [x] Protect presets marked `isBuiltin: true` from deletion.

### Task 3: Save the current configuration as a preset
- [x] Add a Save as Preset button to the menu bar.
- [x] Provide an inline form for selecting a name and icon.
- [x] Capture and save the current state of every display.

### Task 4: List and apply presets
- [x] Show presets in MenuBarView where HiDPIPresetRow used to appear.
- [x] Show each preset's icon, name, and a badge when it matches the current setup.
- [x] Apply a preset when clicked and show a loading spinner.
- [x] Allow long-press or right-click deletion for user-created presets.

## Phase 20: Release preparation ✅
> Details in `docs/roadmap/phase-20.md`.

### Task 1: App icon
- [x] Design the monitor icon and generate every AppIcon.appiconset size.
- [x] Reference AppIcon in project.yml.

### Task 2: Launch at login
- [x] Confirm that the app uses `SMAppService.mainApp` on macOS 13 and later.
- [x] Ask about launching at login on first launch.

### Task 3: DMG packaging
- [x] Create `scripts/build-dmg.sh`.
- [x] Build the Release configuration and package FreeDisplay.app with an Applications shortcut in the DMG.

### Task 4: GitHub release
- [x] Add screenshots to README.md.
- [x] Add CHANGELOG.md.
- [x] Build and package the DMG before calling `gh release create` in `scripts/release.sh`.

### Task 5: UpdateService
- [x] Confirm that update checks use the GitHub Releases API.
- [x] Show a download link when a new version is available.
- [x] Verify the Check for Updates on Launch toggle.
