# Phase 22: Follow built-in display brightness

> Complete. Estimated complexity was high.

## Goal

Replace Intel-only AppleLMUController polling with automatic brightness that tracks the built-in display and scales external displays proportionally. BetterDisplay uses this approach, which works on Apple Silicon.

## Design

macOS already adjusts the built-in display for ambient light. FreeDisplay should:
1. Poll built-in brightness every two seconds through CoreDisplay or `IODisplayGetFloatParameter`.
2. When it changes by more than 2%, apply the user's scale to the external displays.
3. Use DDC VCP 0x10 or software dimming through the gamma table for external brightness.

**APIs**
- Built-in brightness on Apple Silicon uses `CoreDisplay_Display_GetUserBrightness(displayID)`.
- The fallback uses `IODisplayGetFloatParameter(service, kNilOptions, kIODisplayBrightnessKey, &brightness)`.
- Reuse `BrightnessService.setBrightness()` for external displays.

## Tasks

### Task 1: Rewrite AutoBrightnessService
- [x] Remove AppleLMUController sensor polling, including `findSensorPort` and `readAmbientLux`.
- [x] Add `readBuiltinBrightness() -> Double?` to read the built-in level on a 0.0–1.0 scale.
  - Use `CoreDisplay_Display_GetUserBrightness(_ display: CGDirectDisplayID) -> Double` first.
  - Fall back to `IODisplayGetFloatParameter` over IODisplayConnect.
- [x] Replace `lastLux` with `@Published var builtinBrightness: Double = 0`.
- [x] Poll built-in brightness and call BrightnessService with the scaled external target for changes over 2%.
- [x] Calculate `externalTarget = builtinBrightness * sensitivityMultiplier`, with a range of 0.5–1.5 and a default of 1.0.
- [x] Keep the 30-second cooldown after manual adjustments.
- [x] Keep the UserDefaults keys `fd.AutoBrightnessEnabled` and `fd.AutoBrightnessSensitivity`.

**Implementation note.** CoreDisplay is private. Resolve `CoreDisplay_Display_GetUserBrightness` at runtime using `dlopen` and `dlsym`. Read through IOKit if the CoreDisplay call returns zero or an invalid result.

### Task 2: Update AutoBrightnessView
- [x] Remove the `lastLux` readout.
- [x] Show the current built-in brightness percentage using `builtinBrightness`.
- [x] Show "No built-in display detected" when the built-in display is absent.
- [x] Keep the Sensitivity slider and label it "Sync Ratio".
- [x] Explain that the feature adjusts external displays to follow the built-in display.

**Implementation note.** Base `sensorUnavailable` on `builtinBrightness > 0 || hasBuiltinDisplay` in place of the old lux check.

### Task 3: Verify built-in brightness reads
- [x] Temporarily log `CoreDisplay_Display_GetUserBrightness(builtinDisplayID)` from AppDelegate to `~/Desktop/brightness_test.log`.
- [x] Move the brightness slider and verify the value updates in the 0.0–1.0 range.
- [x] Use `IODisplayGetFloatParameter` if CoreDisplay returns zero or an invalid result.
- [x] Remove the temporary code after verification.

**Implementation note.** Identify the built-in display with `CGDisplayIsBuiltin(displayID)`. Use a file for diagnostics when the menu bar app has no visible stdout.

### Task 4: Build and integration checks
- [x] Build successfully.
- [x] Enable auto brightness and check that external brightness follows changes to MacBook brightness.
- [x] Unplug the external display and verify the app stays running. Check the message for setups without a built-in display.
- [x] Update the AutoBrightnessService description in `docs/CODEMAP.md`.

## Acceptance criteria

```bash
# Build successfully
xcodebuild -scheme FreeDisplay -configuration Debug build 2>&1 | tail -3

# Manual checks
# 1. Enable auto brightness, adjust MacBook brightness, and check that the external display follows.
# 2. Move the Sync Ratio slider and check the external display's response.
# 3. Adjust the external brightness manually. Verify auto brightness waits 30 seconds before overwriting it.
# 4. Close the lid or disconnect a display and verify the app stays running.
```
