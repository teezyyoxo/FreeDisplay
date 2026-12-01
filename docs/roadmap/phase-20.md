# Phase 20: Release preparation

> Complete. Estimated complexity was medium.

## Goal

Package FreeDisplay for macOS distribution, including an app icon, code cleanup, a DMG installer, and a GitHub release.

## Tasks

### Task 1: Code cleanup and app icon
- [x] Remove the obsolete `HiDPIPresetRow` from MenuBarView after PresetListView replaces it.
- [x] Find and remove other unused code.
- [x] Generate an app icon with PIL/Pillow featuring a rounded monitor, an F, and a blue-purple gradient.
- [x] Generate all AppIcon.appiconset sizes (16/32/64/128/256/512/1024).
- [x] Create `FreeDisplay/Assets.xcassets/AppIcon.appiconset/Contents.json` and the PNGs.
- [x] Reference the AppIcon asset catalog in project.yml.

**Implementation note.** Generate a 1024×1024 PNG with Python, then resize with `sips -z H W`. Set `ASSETCATALOG_COMPILER_APPICON_NAME: AppIcon` in project.yml.

### Task 2: Launch at Login (SMAppService)
- [x] Migrate `LaunchService.swift` to `SMAppService.mainApp` on macOS 13 and later.
- [x] Replace the old API with `register()` and `unregister()`, importing ServiceManagement.
- [x] Confirm that the `fd.launchAtLogin` toggle still works with SettingsService.
- [x] On first launch, show a one-time prompt when `fd.launchAtLogin` has never been set.

**Implementation note.** Call `SMAppService.mainApp.register()` and check `.status == .enabled`.

### Task 3: Release build, ad-hoc signature, and DMG
- [x] Create the `scripts/build-dmg.sh` script.
- [x] Build with `xcodebuild -scheme FreeDisplay -configuration Release build`.
- [x] When there is no Developer ID, sign with `codesign --force --deep --sign - FreeDisplay.app`.
- [x] Use `hdiutil` to package FreeDisplay.app and an Applications shortcut.
- [x] Document the first-launch Gatekeeper approval in the README.

**Implementation note.** Use `hdiutil create -volname "FreeDisplay" -srcfolder build/ -ov -format UDZO FreeDisplay.dmg`. Without a Developer ID signature, macOS requires manual approval.

### Task 4: README, changelog, and release script
- [x] Write README.md with a summary, feature list, install instructions, screenshot placeholders, and Gatekeeper instructions.
- [x] Write CHANGELOG.md covering major changes from phases 0–20.
- [x] Create `scripts/release.sh` to build, sign, package the DMG, and call `gh release create`.
- [x] Add a download badge to the README.

**Implementation note.** Use placeholders until the app can be run and captured with `screencapture`. Example release command is `gh release create v1.0.0 --title "FreeDisplay v1.0.0" --notes-file CHANGELOG.md *.dmg`.

### Task 5: UpdateService
- [x] Confirm update checks use the GitHub Releases API.
- [x] Use the placeholder `https://api.github.com/repos/OWNER/FreeDisplay/releases/latest` until the release owner is known.
- [x] Show a download link in the menu when a new version is available.
- [x] Verify the Check for Updates on Launch toggle in Settings.

**Implementation note.** Parse `tag_name` from the GitHub Releases API response and compare with `CFBundleShortVersionString`.

## Acceptance criteria

```bash
# Release build
xcodebuild -scheme FreeDisplay -configuration Release build 2>&1 | tail -3

# Package the DMG
./scripts/build-dmg.sh

# Manual checks
# 1. Open the DMG, drag the app to Applications, and launch it.
# 2. Verify the icon in the Dock and Finder.
# 3. Verify the Launch at Login toggle.
# 4. Check that the README and changelog are complete.
```
