# Phase 21: Feature cleanup

> Complete. Estimated complexity was medium.

## Goal

Reduce maintenance by removing display rotation, streaming, picture-in-picture, the separate color mode controls, and the mirroring UI.

## Tasks

### Task 1: Remove rotation
- [x] Remove `Services/RotationService.swift`.
- [x] Remove `Views/RotationView.swift`.
- [x] In `DisplayDetailView.swift`, remove `showRotation`, the rotation DetailRow, RotationView, and loadExpanded/saveExpanded("rotation").
- [x] Remove `rotation: Double` from `DisplayInfo.swift` and check for remaining references.
- [x] In `ConfigProtectionService.swift`, remove the calls to `RotationService.shared.setRotation` and the `ProtectedItems.rotation` and `DisplayConfig.rotation` fields.
- [x] Remove the rotation protection toggle from `ConfigProtectionView.swift`.

**Implementation note.** Search for `RotationService\|RotationView\|\.rotation` to find all references before removal.

### Task 2: Remove streaming, PiP, and video filters
- [x] Remove `Services/ScreenCaptureService.swift`.
- [x] Remove `ViewModels/StreamViewModel.swift`.
- [x] Remove `Views/StreamControlView.swift`.
- [x] Remove `Views/StreamWindow.swift`.
- [x] Remove `Views/PiPControlView.swift`.
- [x] Remove `Views/PiPWindow.swift`.
- [x] Remove `Views/VideoFilterWindow.swift`.
- [x] In `DisplayDetailView.swift`, remove `showStream`, `showPiP`, their DetailRows, and their embedded views.
- [x] Remove VideoFilterMenuEntry and SystemColorMenuEntry from `MenuBarView.swift` where present.

**Implementation note.** Verify that `ScreenCaptureService\|StreamViewModel\|StreamControlView\|PiPControlView\|PiPWindow\|VideoFilter` has no remaining references after removing the seven isolated files.

### Task 3: Remove color mode and mirroring controls
- [x] Remove `Views/ColorModeView.swift`, including its inversion and grayscale controls.
- [x] Remove `Views/MirrorView.swift`. HiDPI still depends on `Services/MirrorService.swift`.
- [x] In `DisplayDetailView.swift`, remove `showColorMode`, `showMirror`, their DetailRows, and their embedded views.
- [x] Remove the `colorModeDesc` state from `DisplayDetailView.swift`. ColorProfile needs `colorSpaceName`.

**Implementation note.** Keep MirrorService.swift because VirtualDisplayService's HiDPI path calls MirrorService.enableMirror and disableMirror.

### Task 4: Build and documentation cleanup
- [x] Run `xcodegen generate && xcodebuild -scheme FreeDisplay -configuration Debug build`.
- [x] Remove deleted files from `docs/CODEMAP.md`.
- [x] Remove deleted features from `README.md`.
- [x] Record the cleanup under v1.1.0 in `CHANGELOG.md`.

## Acceptance criteria

```bash
# Build successfully
xcodebuild -scheme FreeDisplay -configuration Debug build 2>&1 | tail -3

# Confirm files were removed
ls FreeDisplay/Services/RotationService.swift 2>&1  # should not exist
ls FreeDisplay/Views/RotationView.swift 2>&1         # should not exist
ls FreeDisplay/Views/StreamControlView.swift 2>&1    # should not exist

# Check for remaining references
grep -r "RotationService\|RotationView\|StreamControlView\|PiPControlView\|ColorModeView\|MirrorView" FreeDisplay/ --include="*.swift" | grep -v "^Binary"
# should return nothing
```
