# Lessons — Xcode and builds

> Updated 2026-03-05.

## Xcode and builds

- Keep the generated `FreeDisplay.xcodeproj` gitignored and use `project.yml` for shared settings. Generate the project before invoking Xcode or `xcodebuild` in a fresh checkout. `./build.sh` handles generation for release packaging.
- Set `GENERATE_INFOPLIST_FILE: YES` in project.yml to generate Info.plist.
- If calling `SCShareableContent.current` from `@MainActor` produces a Sendable error even with minimal concurrency checks, use `@preconcurrency import ScreenCaptureKit`.
- For singleton Sendable errors, use `@unchecked Sendable` where appropriate and set `SWIFT_STRICT_CONCURRENCY: minimal`.

## Phase 12 wrap-up

- Run `xcodegen generate` to include new service and view files. Otherwise the compiler may report "cannot find in scope".
- Import CoreGraphics to use `CGDirectDisplayID` in service files.
- Import AppKit to use `NSWorkspace.shared`.
- Address Sendable warnings for singleton NSObject subclasses with `@unchecked Sendable`.
- Import ServiceManagement for `SMAppService` on macOS 13 and later.
