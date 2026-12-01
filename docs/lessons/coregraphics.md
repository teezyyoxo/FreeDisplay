# Lessons — CoreGraphics

> Updated 2026-03-05.

## Displays

- During Swift 6 initialization, read values through local variables until all `@Published` properties are initialized. Accessing `self` too early can fail even if the property has been assigned.
- `CGDisplayRegisterReconfigurationCallback` requires a C function pointer. Use a top-level function and pass context via `userInfo`. Use the project's current `Unmanaged.passRetained(self)` and paired release rule for long-lived callbacks.
- Swift 6 deinitializers are nonisolated. Use `nonisolated(unsafe)` only where needed for cleanup of stored state otherwise isolated to `@MainActor`.
- Run `xcodegen generate` if a new Swift file's symbols are missing. An older Xcode project can omit files even if project.yml uses source globbing.
- The macOS 26.2 SDK imported display mode C accessors for width, height, pixel dimensions, refresh rate, and mode ID as Swift properties, such as `mode.width`, `mode.pixelWidth`, and `mode.ioDisplayModeID`. Use the Swift method `mode.isUsableForDesktopGUI()` for desktop eligibility.
- Set `kCGDisplayShowDuplicateLowResolutionModes: true` in the options to `CGDisplayCopyAllDisplayModes` to include scaled modes.
- The macOS 26 SDK imports `CGDisplayCopyColorSpace` as returning nonoptional `CGColorSpace`. Use `colorSpace.name` for its name.
- Bridge optional `CGDisplayMode.pixelEncoding` from `CFString` to `String` after unwrapping.
- The ColorSync constants `kColorSyncDisplayDeviceClass` and `kColorSyncDeviceDefaultProfileID` are `Unmanaged<CFString>?`. Use `@preconcurrency import ColorSync` for the Swift 6 global concurrency diagnostics and borrow the constants with `.takeUnretainedValue()`.
- The public ColorSync headers do not expose `kColorSyncProfileUseSystemSequence`. The initial profile implementation omitted the reset operation.
- Regenerate the Xcode project when adding new Swift files to ensure the compiler includes them.

## HiDPI and resolution

- A display override plist may require the monitor to be enumerated again before macOS loads its modes. Early experiments tried `CGDisplayForceToMirror` and `IOServiceRequestProbe`; the shipped override flow requires reconnection.
- `isUsableForDesktopGUI()` can filter modes that the UI may need to list.

### L-006: macOS 14+ does not dynamically load HiDPI overrides
- **Symptom.** HiDPI modes stayed absent on 2K external displays after writing an override and requesting an IOKit probe.
- **Cause.** Ventura and Sonoma read the plist when the monitor connects and did not re-enumerate its modes dynamically.
- **Historical workaround.** Create a 3840×2160 CGVirtualDisplay with `hiDPI=1` and mirror to obtain 1920×1080 at 2×. L-025 records why the project later abandoned this approach.
- **Lesson.** An override must be loaded on connection. The initial research also explored virtual display mirroring.
- **Date** 2026-03-03

### L-007: NSWindow.isReleasedWhenClosed defaults to true
- **Symptom.** Closing the notch overlay could hang or crash the app.
- **Cause.** The default window lifetime allowed close() to release the window while the overlay dictionary still referred to it.
- **Solution.** Set `isReleasedWhenClosed = false` immediately after creating the window.
- **Lesson.** PiPWindow, StreamWindow, and VideoFilterWindow already did this. NotchOverlayManager had missed it.
- **Date** 2026-03-03

## Virtual displays

- `CGVirtualDisplay`, `CGVirtualDisplayDescriptor`, `CGVirtualDisplaySettings`, and `CGVirtualDisplayMode` are private CoreGraphics symbols. They are exported in the TBD but absent from macOS 26 public headers and Swift interfaces.
- BetterDisplay and BetterDummy declare the interfaces in bridging headers. The project requires explicit approval for new private API work.
- Read [B-002](../BLOCKING.md) for the recorded approval.

### L-020: CGVirtualDisplay requires a nonzero vendorID
- **Symptom.** `CGVirtualDisplay(descriptor:)` returned nil without an error.
- **Cause.** WindowServer rejected `vendorID = 0`. The node-mac-virtual-display implementation uses `0xEEEE`.
- **Solution.** Use `vendorID = 0xEEEE`, `productID = 0x0001`, and `serialNum = 0x0001`.
- **Lesson.** Check undocumented constraints against a working implementation.
- **Date** 2026-03-04

### L-021: Initialize CGVirtualDisplay on the main thread
- **Symptom.** The initializer returned nil on a background queue and succeeded on the main thread.
- **Cause.** WindowServer requires main-thread initialization.
- **Solution.** Build the descriptor and initialize it on `@MainActor`. Run `apply(settings)` and the historical `enableMirror` operation in the background with `runWithTimeout`.
- **Lesson.** Methods on the same type can require different threads.
- **Date** 2026-03-04

### L-022: Match bridging header properties to the runtime
- **Symptom.** `-[CGVirtualDisplayDescriptor setMaxPixelSize:]: unrecognized selector` caused a crash.
- **Cause.** The header declared `maxPixelSize` as CGSize. The runtime exposes `maxPixelsWide` and `maxPixelsHigh` as uint32_t.
- **Solution.** Verify names and types against Chromium's `virtual_display_mac_util.mm`.
- **Lesson.** Use known working interfaces to verify private API declarations.
- **Date** 2026-03-04

### L-023: Keep virtual HiDPI sessions out of autoCreate
- **Symptom.** Stale virtual displays accumulated on every launch until creation failed.
- **Cause.** `autoCreate: true` recreated persisted virtual displays without their mirror state.
- **Solution.** Keep HiDPI configurations in memory with `autoCreate: false`, and clear stale entries on launch.
- **Lesson.** Recreating a configuration that depends on a prior runtime relationship can lose essential context.
- **Date** 2026-03-04

### L-024: CGDisplayMirrorsDisplay may miss an active mirror
- **Symptom.** Mode changes failed because `CGDisplayMirrorsDisplay(physicalID)` returned `kCGNullDirectDisplay`.
- **Cause.** The mirror query could miss a relationship created by `CGConfigureDisplayMirrorOfDisplay`.
- **Solution.** Fall back to `VirtualDisplayService.virtualDisplayID(for:)` from `resolvedTargetDisplayID()`.
- **Lesson.** Verify system calls under the configurations the feature relies on.
- **Date** 2026-03-04

### L-025: Use plist overrides for HiDPI
- **Symptom.** Mirroring a virtual display to an external monitor triggered macOS mirroring controls, pointer stutter across displays, and forced mirror mode.
- **Cause.** WindowServer treats `CGConfigureDisplayMirrorOfDisplay` as a full hardware mirror reconfiguration on Apple Silicon.
- **Solution.** Follow the plist override approach and write to `/Library/Displays/Contents/Resources/Overrides/` using NSAppleScript administrator authorization. Reconnect the monitor to load the modes.
- **Lesson.** Avoid creating a hardware mirror for HiDPI on Apple Silicon.

### L-026: Load private symbols with dlsym
- **Symptom.** An `@_silgen_name("CoreDisplay_Display_GetUserBrightness")` declaration built until link time, then failed with an undefined symbol.
- **Cause.** CoreDisplay is outside the default link path. `@_silgen_name` expects the symbol to be available at link time.
- **Solution.** Load the framework with `dlopen` and resolve the symbol with `dlsym`.
- **Lesson.** Resolve private framework symbols at runtime.

### L-027: Distinguish current resolution from the native resolution
- **Symptom.** The override's scale-resolutions array was empty.
- **Cause.** `display.pixelWidth/pixelHeight` from `CGDisplayPixelsWide/High` described the current mode, which could be below the native resolution.
- **Solution.** Select the maximum available mode by width times height for the native resolution.
- **Lesson.** The current pixel dimensions can differ from the panel's native dimensions.
