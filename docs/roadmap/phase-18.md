# Phase 18: Stability improvements

> Complete. Estimated complexity was medium.

## Goal

Extend timeout protection for blocking CoreGraphics calls throughout the project. Restore HiDPI after sleep and wake, and reapply display arrangement after configuration changes.

## Tasks

### Task 1: Share timeout protection for blocking CoreGraphics calls
- [x] Extract VirtualDisplayService's `runWithTimeout` into a shared utility in `Utilities/` or `Services/CGHelpers.swift`.
- [x] Wrap `CGCompleteDisplayConfiguration` in `runWithTimeout` for MirrorService's `enableMirror` and `disableMirror`.
- [x] Wrap `CGCompleteDisplayConfiguration` in `runWithTimeout` for ArrangementService's `setPosition`.
- [x] Give ResolutionService's `applyModeSync` a 10-second timeout on `CGCompleteDisplayConfiguration`.

**Implementation note.** Reuse the timeout pattern verified in VirtualDisplayService and observe the `@Sendable` constraints.

### Task 2: Rearrange displays automatically after reconfiguration
- [x] Register `CGDisplayRegisterReconfigurationCallback` in AppDelegate or DisplayManager.
- [x] Detect completion by waiting for a callback without `beginConfigurationFlag` after receiving one with the flag.
- [x] Call `displayManager.arrangeExternalAboveBuiltin()` 500 ms after configuration completes.
- [x] Debounce callbacks so only the last callback in a 500 ms window triggers an arrangement.

**Implementation note.** Pass the callback context with `Unmanaged.passRetained(self)` to keep the pointer valid. Dispatch to the main thread using `DispatchQueue.main.async` because the callback runs on a system thread.

### Task 3: Restore HiDPI after sleep and wake
- [x] In AppDelegate's `didWakeNotification` handler, check `VirtualDisplayService.hiDPIActiveDisplayIDs` for active sessions.
- [x] Use `CGDisplayIsOnline` to check each virtual display. Recreate, mirror, and set the resolution for any missing display.
- [x] Restore in this order: create → apply settings → wait 500 ms → mirror → wait 500 ms → setDisplayMode → arrangeExternalAboveBuiltin.
- [x] Store HiDPI state under `fd.hiDPI.activePhysicalIDs` in UserDefaults so the app can also restore it on restart.

**Implementation note.** Wait two seconds at the start of recovery for WindowServer to settle after wake. See VirtualDisplayService's `enableHiDPIVirtual` flow.

### Task 4: Error recovery and user feedback
- [x] Report a CoreGraphics timeout in the menu bar through `statusMessage`.
- [x] Prompt the user to enable HiDPI again if recovery fails.
- [x] Disable HiDPI and notify the user after three consecutive failures.

**Implementation note.** Reuse the `statusMessage` pattern in HiDPIVirtualRowView.

## Acceptance criteria

```bash
# Build successfully
xcodebuild -scheme FreeDisplay -configuration Debug build 2>&1 | tail -3

# Manual checks
# 1. Enable HiDPI, close the lid to sleep, and wake. Verify HiDPI and display arrangement recover.
# 2. Enable HiDPI, unplug the external display, and reconnect it. Verify the app stays running.
# 3. Change resolutions and verify the external display stays directly above the built-in display.
```
