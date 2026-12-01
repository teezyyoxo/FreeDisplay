# Module Relationships — FreeDisplay

> Module relationships, dependencies between services, and data flow. See [CLAUDE.md](CLAUDE.md) for a quick reference and [file-tree.md](file-tree.md) for file locations.

---

## Module relationship diagram

```
App (FreeDisplayApp)
  └── @StateObject DisplayManager
        └── @Published [DisplayInfo]
              └── MenuBarView (@EnvironmentObject DisplayManager)
                    ├── DisplayRowView
                    │     └── DisplayDetailView  ← 12 sections in three groups
                    │           ├── BrightnessSliderView     → BrightnessService → DDCService
                    │           ├── ResolutionSliderView     → ResolutionService
                    │           ├── DisplayModeListView      → ResolutionService
                    │           ├── ColorProfileView         → ColorProfileService
                    │           ├── ImageAdjustmentView      → GammaService
                    │           ├── MainDisplayView          → ArrangementService
                    │           ├── NotchView                → NotchOverlayManager
                    │           └── HiDPIVirtualRowView      → VirtualDisplayService
                    ├── ArrangementView          → ArrangementService
                    ├── VirtualDisplayView       → VirtualDisplayService
                    ├── AutoBrightnessView       → AutoBrightnessService → BrightnessService
                    ├── SystemColorMenuEntry     → SystemColorView → SettingsService
                    └── SettingsView             → SettingsService, LaunchService
```

---

## Service dependencies

```
BrightnessService ──────────→ DDCService (read and write external monitor brightness)
AutoBrightnessService ──────→ BrightnessService (apply the computed brightness)
DisplayManager ─────────────→ BrightnessService (initialize brightness asynchronously during refresh)
               ─────────────→ ArrangementService (setAsMainDisplay)
               ─────────────→ arrangeExternalAboveBuiltin() (automatic arrangement on hot-plug)

CGHelpers (shared utility) ─→ WindowServer IPC timeout protection:
  ArrangementService (setPosition/setAsMainDisplay CG transactions)
  MirrorService (enableMirror/disableMirror CG transactions)
  ResolutionService (applyModeSync CG transaction)
  VirtualDisplayService (CGVirtualDisplay apply transaction)

GammaService ───────────────→ sole writer of CGSetDisplayTransferByFormula/Table
  BrightnessService ────────→ GammaService (write software brightness)
  Views must use GammaService for gamma changes.
  Use GammaService.resetSingleDisplay(displayID) for per-display reset.

ResolutionService ──────────→ VirtualDisplayService.virtualDisplayID(for:) (mirror detection fallback)
```

---

## Data flow

```
One-way data flow:
  CGDisplayAPI / IOKit → Services → DisplayInfo (@Published) → Views (reactive SwiftUI)
  User interaction    → Views   → Services → Hardware

Sleep and wake:
  NSWorkspace.didWakeNotification → AppDelegate
    → GammaService.reapplyIfNeeded()
    → BrightnessService.reapplySoftwareBrightnessIfNeeded()

Hot-plug:
  CGDisplayRegisterReconfigurationCallback → DisplayManager.displayReconfigCallback
    → refreshDisplays()
    → arrangeExternalAboveBuiltin()
    → update @Published displays → views redraw

Historical virtual HiDPI flow (session only):
  VirtualDisplayView → VirtualDisplayService.enableHiDPIVirtual()
    → CGVirtualDisplay(descriptor:) [main thread, vendorID=0xEEEE]
    → MirrorService.enableMirror() [background, CGHelpers.runWithTimeout]
    → HiDPI modes become available until restart
```
