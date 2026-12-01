# Lessons — SwiftUI and UI

> Updated 2026-03-05.

## SwiftUI / MenuBarExtra

- Use `.menuBarExtraStyle(.window)` for custom SwiftUI content. The default menu style handles Button and Toggle.
- Set `INFOPLIST_KEY_LSUIElement: true` in project.yml to hide the Dock icon.

## UI animation in phase 12

- Use `withAnimation(.easeInOut(duration: 0.2)) { state.toggle() }` for expand and collapse animations. This avoids assigning an animation to the whole container.
- Use `.transition(.opacity.combined(with: .move(edge: .top)))` for content that appears to slide out from beneath a button.
- Views in the same module can use the shared `MenuItemIcon` from MenuBarView.swift.
- Semantic colors communicate function. Green signals protection, red media, orange brightness, gray settings, and purple color management.

## DDC caching in phase 12

- DDC reads can take over 50 ms. Cache reads for five seconds using a dictionary and an `NSLock`, and invalidate the relevant cache entry after each write.
- Store entries in `[CGDirectDisplayID: [UInt8: VCPCacheEntry]]` to invalidate by display and VCP code.
- Pair `NSLock.lock()` with `unlock()`. Use `defer { lock.unlock() }` to cover early returns.

## SwiftUI performance

- A change to an `@Published` property redraws all views observing that object. Use smaller observable objects or localize state with `@State`.
- Move synchronous IOKit or CoreGraphics calls such as `CGDisplayCopyColorSpace` out of `body`. Load state through `onAppear` or `task {}`.
- SwiftUI cannot render a loading indicator between the synchronous statements in `isSwitching = true; syncCall(); isSwitching = false`. Use async/await to give it a chance to redraw.
- Use `@ObservedObject` for a shared singleton to avoid recreating its observation as a `@StateObject` when a view is rebuilt.
- Gamma tables written with `CGSetDisplayTransferByFormula` outlive the view. Restore them through GammaService when needed. The original global restore advice has been superseded by per-display cleanup.
