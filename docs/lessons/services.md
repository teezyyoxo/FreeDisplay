# Lessons — Service coordination, concurrency, and resources

> Updated 2026-03-05.

## Service coordination (rounds 3–4)

### L-008: Multiple writers overwrite the same CoreGraphics resource
- **Symptom.** Moving the brightness slider removed an image gamma adjustment, and applying gamma could remove software dimming.
- **Cause.** GammaService and BrightnessService both wrote the display transfer function. The latest write replaced the previous one.
- **Solution.** Make GammaService the sole writer. BrightnessService stores the software factor, which applyFormula multiplies into rHi, gHi, and bHi.
- **Lesson.** Assign a single resource owner and let other services provide inputs through its interface.
- **Date** 2026-03-04

### L-009: Sleep and wake can reset the display transfer function
- **Symptom.** Gamma adjustments and software brightness disappeared after sleep.
- **Cause.** macOS reset the transfer function to the display default.
- **Solution.** Observe NSWorkspace.didWakeNotification and reapply adjustments after a 500 ms delay.
- **Lesson.** Include wake recovery when testing changes to display state.
- **Date** 2026-03-04

### L-010: Retain the context of a display reconfiguration callback
- **Symptom.** A C callback could access a dangling pointer.
- **Cause.** passUnretained does not extend the lifetime of self.
- **Solution.** Use passRetained and release after unregistering, for example in stopMonitoring or deinit.
- **Lesson.** Keep context alive for both DisplayManager and any other long-lived C observer. ConfigProtectionService was another example.
- **Date** 2026-03-04

### L-011: Automatic brightness needs a manual-adjustment cooldown
- **Symptom.** AutoBrightness overwrote manual changes after two seconds.
- **Cause.** applyBrightness checked how much brightness changed but did not check when the user last acted.
- **Solution.** Add isAutoAdjust to setBrightness. Record lastManualAdjustDate for manual adjustments and defer automatic changes for 30 seconds.
- **Lesson.** Let manual changes take precedence for the cooldown period.
- **Date** 2026-03-04

## Concurrency and resource management (round 5)

### L-012: Protect GammaService's activeAdjustments dictionary
- **Symptom.** BrightnessService could read hasActiveAdjustment from a background queue while GammaService wrote activeAdjustments from the main actor.
- **Cause.** Concurrent unsynchronized dictionary access can corrupt state or crash.
- **Solution.** Guard reads and writes with NSLock, including hasActiveAdjustment, apply, reapply, and reset.
- **Lesson.** Synchronize mutable state shared across isolation boundaries.
- **Date** 2026-03-04

### L-013: Apply the brightness factor on the quantized gamma path
- **Symptom.** Software brightness had no effect when quantizationLevels was below 256.
- **Cause.** applyFormula read the brightness factor and applyQuantizedTable omitted it.
- **Solution.** Use the same brightness factor to scale rHi, gHi, and bHi on the quantized path.
- **Lesson.** Keep shared adjustments consistent across a service's code paths.
- **Date** 2026-03-04

### L-014: Restore software brightness before gamma on wake
- **Symptom.** The display briefly flashed at full brightness after wake.
- **Cause.** Applying gamma before restoring the software factor wrote a factor of 1.0 to the hardware.
- **Solution.** Restore BrightnessService state before reapplying GammaService adjustments.
- **Lesson.** Reapply state in dependency order. GammaService uses BrightnessService's factor.
- **Date** 2026-03-04

### L-015: Closing an NSWindow must stop its SCStream
- **Symptom.** The stream kept running after the user closed a PiP or streaming window with the red close button.
- **Cause.** The window controller did not handle NSWindowDelegate.windowWillClose.
- **Solution.** Set the window delegate and call viewModel.stopCapture() from windowWillClose in both controllers.
- **Lesson.** Clean up resources whichever close control the user selects.
- **Date** 2026-03-04

### L-016: Collect dictionary removals before mutating the collection
- **Symptom.** NotchOverlayManager.screenParametersChanged() called removeValue while iterating overlayWindows.
- **Cause.** Mutating the collection being iterated can invalidate the iteration.
- **Solution.** Collect the keys first and remove them after the loop.
- **Lesson.** Separate iteration and mutation where the original collection must stay stable.
- **Date** 2026-03-04

### L-017: Namespace UserDefaults keys
- **Symptom.** SettingsService, AutoBrightnessService, and ConfigProtectionService used bare keys such as launchAtLogin.
- **Cause.** Bare keys could collide with system defaults or library keys.
- **Solution.** Prefix them with `fd.`, as in `fd.launchAtLogin` and `fd.AutoBrightnessEnabled`.
- **Lesson.** Use the `<app_prefix>.<key>` convention for defaults.
- **Date** 2026-03-04

### L-018: Resolve mirror relationships from the mirroring display
- **Symptom.** refreshMirrorState queried `CGDisplayMirrorsDisplay(source)` and got no result.
- **Cause.** The query takes the display doing the mirroring and returns the source it mirrors.
- **Solution.** Find the candidate for which `CGDisplayMirrorsDisplay(candidate) == source`.
- **Lesson.** Distinguish the mirroring display from the source display.
- **Date** 2026-03-04

### L-019: Release an IOPMAssertion before replacing it
- **Symptom.** Repeatedly enabling Prevent Sleep leaked assertions because the previous ID was overwritten.
- **Cause.** createSleepAssertion() replaced a nonzero sleepAssertionID without releasing it.
- **Solution.** Release the existing assertion before creating a new one. Keep the assertion on view disappearance while the toggle is enabled.
- **Lesson.** Pair acquisition and release for every system resource, including assertions and IOKit iterators.
- **Date** 2026-03-04

### L-028: HDR brightness needs potential and current EDR headroom
- Use `NSScreen.maximumPotentialExtendedDynamicRangeColorComponentValue` for capability detection, not a user-facing percentage limit. Current headroom may be 1 until HDR content is presented.
- Render floating-point extended-linear content with `CAMetalLayer.wantsExtendedDynamicRangeContent`; clamp the desktop multiplier to `maximumExtendedDynamicRangeColorComponentValue`, refreshed while boosting.
- Run renderer checks under an actual AppKit event loop. An async command-line main alone does not drive MTKView/Timer rendering and can falsely suggest HDR activation failed.
- Keep hardware brightness at 100% in the extra range; avoid redundant DDC writes. Software dimming must still go through GammaService, and boost overlays must be removed below/equal to 100%, on disconnect, sleep and quit.
- Date: 2026-10-28

### L-029: Brightness targets, menu tracking and HDR steps must share one scale
- Publish the accepted target immediately. Animate physical writes separately so key repeats accumulate correctly and sliders/HUDs never show in-flight values. Guard late hardware readbacks against overwriting newer targets.
- Use direct slider bindings and flush the final value; an onChange guarded by drag state can miss a release-time change. Throttle only hardware I/O, not model updates or HDR rendering.
- Main-thread animation, Metal presentation, permission retry and HUD-dismissal timers must run in common modes. Explicitly test `NSEventTrackingRunLoopMode`; a successful default-mode renderer smoke test misses menu-open stalls.
- The HDR range is three control levels (110/120/130), mapped across current EDR headroom. Potential EDR headroom is not the control scale and must not advertise hundreds of ineffective slider percentages.
- Use a session-stage tap at the head of the login-session stream to consume handled media brightness events before the native HUD. A HID-stage tap can install but miss these media events. Keep recording/disabled-routing/other-key pass-through intact. No new private API is needed for a custom HUD.
- Date: 2026-10-28

### L-030: A registered event tap is not proof of hardware-key delivery
- The HID-stage tap registered successfully with mask 0x4c00 and reported enabled, yet the user’s media brightness keys bypassed FreeDisplay. Direct callback tests passed because they bypassed WindowServer routing.
- Restore `cgSessionEventTap` + `headInsertEventTap` for the media/system-defined brightness stream. Verify physical-key reception, modifier shortcuts, secondary-pointer routing, live model updates and the visible HUD. Do not describe handler-only tests as end-to-end keyboard verification.
- Recover indefinitely from invalid/disabled taps and permission-state changes; expose an event count separately from installed status. Record only brightness/configured shortcut diagnostics, not ordinary typing.
- Refresh the app bundle directory modification date after export/copy. `ditto` can preserve an old folder date even with a fresh executable and correct build hash.
- Verified: main 120 → 110, secondary 28 → 21.75 via Option+Brightness Down, and user-confirmed secondary-pointer slider/HUD behavior.
- Date: 2026-10-28

### L-031: EDR headroom and selected multiplier do not prove visible desktop boost
- The screen reported current EDR headroom around 2.2×, and regression assertions showed increasing multipliers, but a `CIMultiplyCompositing` filter object on the Metal layer did not brighten the desktop across windows.
- Pass the render-server `multiply` mode through the existing `CALayer.compositingFilter` property to composite the extended-range surface with the desktop backdrop. Keep rendering floating-point extended-linear pixels.
- A renderer that selects the expected clear color can still fail in desktop composition. Separate command/state tests from a real 100% versus 130% comparison; do not label the former as verified visible output.
- The user confirmed visible extra brightness in build 3CoNW9B after the compositor correction. Keyboard/session-tap handling was unchanged.
- Date: 2026-10-28

### L-033: HDR captures can differ from physical display output
- On the G32QC A with macOS 26.7.1, ScreenCaptureKit reported brighter values for a synthetic patch under the multiply overlay. On the panel, the user saw a difference only for a directly rendered reference patch. Verify the physical panel before treating capture or multiplier results as confirmation.
- Keep the full-screen boost window transparent until Metal completes its first boost frame. A white drawable can cover the desktop while AppKit is still attaching the compositing layer.
- Date: 2026-11-30

### L-035: Give development builds their own permission identity
- macOS logged code requirement mismatches when the installed FreeDisplay app and an Xcode Debug copy shared a bundle ID. The Debug copy was running while the user expected the installed app's permission grants.
- Use a separate Debug bundle identifier while keeping one running instance across the two configurations. Show the running bundle path in settings so the user can select the matching copy.
- An ad-hoc signature identifies an exact build by its code hash. Sign successive local Release builds with the same developer identity to give macOS a compatible designated requirement. The user still grants Accessibility for the signed app in System Settings.
- Use the public request APIs and open the privacy pane when access is unavailable. Accessibility covers event listening as well as posting. See [Apple Developer Technical Support](https://developer.apple.com/forums/thread/828052).
- After approving the certificate-signed v1.1.2 build in `/Applications`, the user confirmed that the monitor was running and brightness keys worked. The live log recorded a session tap and routed physical events to the Gigabyte. A second build signed with the same identity satisfied the installed app's designated requirement.
- Date: 2026-12-01
