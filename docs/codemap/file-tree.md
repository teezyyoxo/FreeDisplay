# File Tree — FreeDisplay (Annotated)

> Annotated project tree. See [CLAUDE.md](CLAUDE.md) for a quick reference and [relationships.md](relationships.md) for module relationships.

---

```
FreeDisplay/
├── docs/                           # Project documentation
│   ├── roadmap/                    # Phase plans. Preserve the generated structure.
│   │   ├── CLAUDE.md               # Roadmap overview and current phase
│   │   ├── phase-0.md              # Phase 0: Project setup
│   │   ├── phase-1.md              # Phase 1: Display enumeration and menu entry
│   │   ├── phase-2.md              # Phase 2: DDC brightness and contrast
│   │   ├── phase-3.md              # Phase 3: Resolution switching
│   │   ├── phase-4.md              # Phase 4: Rotation and arrangement
│   │   ├── phase-5.md              # Phase 5: ICC color management
│   │   ├── phase-6.md              # Phase 6: Gamma and software filters
│   │   ├── phase-7.md              # Phase 7: Advanced display management
│   │   ├── phase-8.md              # Phase 8: Mirroring
│   │   ├── phase-9.md              # Phase 9: Screen streaming and picture-in-picture
│   │   ├── phase-10.md             # Phase 10: Virtual displays
│   │   ├── phase-11.md             # Phase 11: Automatic brightness and configuration protection
│   │   ├── phase-12.md             # Phase 12: System color picker, video filters, and settings
│   │   ├── phase-13.md             # Phase 13: Critical bug fixes
│   │   ├── phase-14.md             # Phase 14: Performance
│   │   ├── phase-15.md             # Phase 15: Additional features
│   │   ├── phase-16.md             # Phase 16: Virtual HiDPI and presets
│   │   └── phase-17.md             # Phase 17: UI polish
│   ├── codemap/                    # Code map
│   │   ├── CLAUDE.md               # Quick reference covering modules, risks, and common tasks
│   │   ├── file-tree.md            # Annotated tree (this file)
│   │   └── relationships.md        # Module relationships, service dependencies, and data flow
│   ├── BLOCKING.md                 # Blocking issues to check before starting work
│   ├── brightness-routing.md         # DDC identity routing incident, safeguards and hardware verification
│   ├── hdr-brightness.md             # HDR/XDR extra brightness: controls, architecture and hardware verification
│   ├── habits.md                   # Development preferences and working habits
│   ├── lessons.md                  # Lessons and troubleshooting
│   └── ROADMAP.md                  # Overall progress tracked through checkboxes
├── FreeDisplay/                    # Swift sources included by XcodeGen
│   ├── App/                        # App entry point and SwiftUI lifecycle
│   │   ├── AppDelegate.swift       # NSApplicationDelegate, single instance, keyboard service startup, and exit cleanup
│   │   └── FreeDisplayApp.swift    # Creates DisplayManager and installs MenuBarView from the @main entry point
│   ├── Models/                     # Data models without side effects
│   │   ├── BrightnessScale.swift          # Shared native/HDR stepping, slider geometry, EDR mapping and legacy-level migration
│   │   ├── DDCDisplayRouting.swift     # Pure framebuffer-port/monitor identity matching and validated VCP reply parsing
│   │   ├── DisplayInfo.swift       # Core observable display model. Check its view and service consumers when changing properties.
│   │   ├── DisplayMode.swift       # Display mode value type for resolution, refresh rate, and HiDPI. Enumeration feeds mode selection and display.
│   │   └── DisplayPreset.swift     # Codable DisplayPreset and per-display DisplayPresetEntry, stored by PresetService
│   ├── Services/                   # Business logic and system framework integration
│   │   ├── ArrangementService.swift        # Display positions and primary display. Asynchronous CoreGraphics transactions use CGHelpers.runWithTimeout.
│   │   ├── AutoBrightnessService.swift     # Reads built-in brightness and scales the external display target.
│   │   ├── BrightnessKeyService.swift      # Session-stage media/F14/F15 interception, pointer/shortcut routing, persistent health recovery and event diagnostics
│   │   ├── BrightnessHUDService.swift      # FreeDisplay HUD panels: per-display percentage, native/HDR segments, common-mode dismissal
│   │   ├── BrightnessService.swift         # Shared brightness path for sliders, shortcuts, and presets. Uses built-in system control, DDC VCP 0x10, GammaService dimming, or HDRBrightnessService above 100%.
│   │   ├── CGHelpers.swift                 # CGHelpers.runWithTimeout(seconds:fallback:operation:) bounds background WindowServer IPC for arrangement, mirroring, resolution, and virtual displays.
│   │   ├── ColorProfileService.swift       # Enumerates ICC profiles in three system locations and changes the active profile through ColorSync.
│   │   ├── DDCService.swift                # DDC/CI over IOKit. Matches ports and unique display identity, validates VCP replies, caches for five seconds, cancels old generations, and retries up to three times.
│   │   ├── DisplayManager.swift            # Enumerates online displays, handles hot-plug, wake, and reused IDs, manages DDC identity snapshots, and arranges external displays. Publishes the display list globally.
│   │   ├── GammaService.swift              # Sole writer of gamma and software brightness tables. Supports contrast, gain, temperature, quantization, and inversion.
│   │   ├── HDRBrightnessService.swift      # Public EDR/Metal multiply overlays, compatible-display default (UUID), three HDR levels, current-headroom mapping, wake/reconnect cleanup
│   │   ├── HiDPIService.swift              # Writes HiDPI display override plists under /Library/Displays/ with administrator authorization.
│   │   ├── LaunchService.swift             # Manages launch at login through SMAppService.
│   │   ├── MirrorService.swift             # Starts and stops hardware mirroring with timed asynchronous CoreGraphics transactions.
│   │   ├── NotchOverlayManager.swift       # Creates a black screenSaver-level NSWindow over the built-in display notch.
│   │   ├── ResolutionService.swift         # Switches display modes using CGConfigureDisplayWithDisplayMode and timed CG transactions. Includes a virtual display fallback for mirror detection.
│   │   ├── SettingsService.swift           # Persists global and display settings in UserDefaults and JSON. Use fd. keys and preserve compatibility.
│   │   ├── UpdateService.swift             # Checks GitHub Releases and compares semantic versions.
│   │   ├── VirtualDisplayService.swift     # Creates and destroys CGVirtualDisplay instances on the main thread using a nonzero vendor ID such as 0xEEEE. Uses timeout protection, hiDPILog diagnostics, and Sendable extensions.
│   │   └── PresetService.swift             # Captures current displays through DisplayManagerAccessor and saves, loads, and applies presets from ~/Library/Application Support/FreeDisplay/presets.json.
│   ├── Utilities/                  # Utility extensions
│   │   └── NSScreenExtension.swift         # Finds NSScreen by CGDirectDisplayID and exposes the screen's display ID. Used by notch controls.
│   ├── FreeDisplay-Bridging-Header.h       # Declares CGVirtualDisplay and IOAVService. Chromium's reference uses maxPixelsWide and maxPixelsHigh.
│   └── Views/                      # SwiftUI views
│       ├── ArrangementView.swift           # Drag-and-drop arrangement with distinct built-in and external thumbnails and a primary display action.
│       ├── AutoBrightnessView.swift        # Automatic brightness toggle, sensitivity slider, and built-in brightness readout.
│       ├── BrightnessHUDView.swift         # Read-only brightness HUD: native orange bar plus three blue HDR steps
│       ├── BrightnessSliderView.swift      # Per-display and combined sliders with a 100% boundary, HDR toggle, stepped boost, and keyboard synchronization.
│       ├── ColorProfileView.swift          # Recommended and all ICC profiles and switching through ColorProfileService.
│       ├── DisplayDetailView.swift         # Expandable per-display controls grouped into sections. Coordinate additions and removals with MenuBarView.
│       ├── DisplayModeListView.swift       # Native, HiDPI, and other modes with favorites and click-to-switch.
│       ├── ImageAdjustmentView.swift       # Contrast, gamma, gain, color temperature, channel adjustments, quantization, and inversion through GammaService.
│       ├── MainDisplayView.swift           # Sets or identifies the primary display through ArrangementService.
│       ├── MenuBarView.swift               # Menu bar root with display cards, tools, settings, and PresetListView.
│       ├── NotchView.swift                 # Notch information and mask toggle for built-in displays with a notch.
│       ├── ResolutionSliderView.swift      # Horizontal mode slider that applies on release and reads DisplayInfo.availableModes.
│       ├── SystemColorView.swift           # NSColorSampler, HEX/RGB/HSB values, and persistent color history through SettingsService.
│       ├── HiDPIView.swift                 # Shows, installs, and removes HiDPI plist overrides through HiDPIService.
│       ├── VirtualDisplayView.swift        # Lists and creates virtual displays through VirtualDisplayService.
│       └── SavePresetView.swift            # Saves the current setup with a preset name and icon through PresetService.
├── FreeDisplay.xcodeproj/          # Local, gitignored project generated by XcodeGen
├── .gitignore                      # Git ignore rules
├── tests/                         # BrightnessRegression/run-brightness.sh: services/rendering with stubbed hardware; DDCRoutingRegression/run-ddc-routing.sh: real DDC matcher/parser/queue
├── build.sh                        # Build and package script
├── CLAUDE.md                       # Local project guidance and implementation decisions
└── project.yml                     # XcodeGen configuration. Regenerate the project after editing.
```
