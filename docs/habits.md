# Working habits — FreeDisplay

> Updated 2026-03-02.

## Build and test

- Debug build from the checkout root: `xcodebuild -scheme FreeDisplay -configuration Debug build 2>&1 | tail -5`
- Run `xcodegen generate` after cloning or changing `project.yml`. The packaging script generates the project before archiving.
- Use the last few lines of build output for a quick status check.

## Code style

- Keep SwiftUI views declarative and move complex logic into view models or services.
- Mark ObservableObject classes `@MainActor` for Swift 6 concurrency.
- Services use shared instances through `static let shared` and mark them `@unchecked Sendable` where appropriate.

## Project management

- Manage the Xcode project through XcodeGen.
- Place new source files under the appropriate FreeDisplay/ subdirectory so XcodeGen picks them up.
- Update the roadmap checkboxes when a phase is complete.

## Verification when delegating

- Give agents exact changes to make, including the affected code, where possible.
- Check runtime behavior as well as successful builds.
- Verify hardware-dependent behavior such as DDC and IOKit on real hardware.

## Multi-agent review workflow (rounds 3–4)

- Use four read-only agents to scan in parallel before assigning fixes. Pass the collected findings to the agents making changes.
- Trace each feature from user input through UI, service, system call, and callback. Interactions between services can escape a file-by-file review.
- Fix P0 issues first and compile each batch to make failures easier to trace.
- Resolve warnings before ending a round.

## SwiftUI components

- Give rows that need hover or loading state their own struct so they can store `@State`.
- Name reusable rows `XxxRow` or `XxxRowView` and mark private structs `private`.
- The standard hover pattern uses `@State private var isHovered = false`, `.background(Color.primary.opacity(isHovered ? 0.06 : 0))`, `.onHover { isHovered = $0 }`, and `.animation(.easeInOut(duration: 0.15), value: isHovered)`.

## Multi-agent UI workflow (validated over three rounds)

- Divide the menu bar, detail views, sliders, and feature views by area. Assign one editor per file.
- Have agents read the full file before applying the requested changes.
- Run `xcodebuild` after the group finishes.
- Identify the target struct, `@State` property, and modifier code in the assignment.

## Debugging

- If stdout and stderr are unavailable, as with a menu bar app, trace execution through a file such as `~/Desktop/xxx_debug.log`.
- Verify private API names and calling conventions against working implementations such as Chromium, BetterDisplay, or node-mac-virtual-display.

## UI patterns

- Use a single toggle for a linked group of actions when the user always performs them together. The original virtual display preset combined creation, resolution selection, and arrangement.

## HiDPI development

- Write HiDPI overrides to `/Library/Displays/Contents/Resources/Overrides/`. Writing there requires administrator approval through NSAppleScript. Reconnect the display to load the modes.
- Omit `DisplayProductName` from the override so macOS keeps the existing display name.
- Find the native resolution from `availableModes.max()`. `CGDisplayPixelsWide/High` reports the current mode.
- Load private frameworks through `dlopen` and `dlsym` to avoid link errors from `@_silgen_name`.
