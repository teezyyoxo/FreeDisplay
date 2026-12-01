# Blocking Issues — FreeDisplay

> Read before starting work. Resolve open P0 and P1 issues first.

## Scheduling

1. Resolve P0 and P1 issues in priority order before working on the roadmap.
2. Handle P2 issues alongside roadmap work.
3. Move resolved issues to the section below and record the solution.
4. Add new blockers here as they arise.

---

## 🔴 P0 — Blocking

None.

---

## 🟡 P1 — High priority

None.

---

## 🔵 P2 — Standard priority

### B-005: G32QC A HDR boost is ineffective on macOS 26.7.1
- The 110–130% targets are accepted and macOS reports approximately 2.90× current EDR headroom. The physical display does not visibly brighten, even with image adjustments paused. See [HDR brightness verification](hdr-brightness.md#verification-2026-10-28).

---

## ✅ Resolved

### ~~B-004: Virtual HiDPI triggered mirroring UI and pointer stutter~~
- **Solution.** Apple Silicon entered hardware mirroring when called through `CGConfigureDisplayMirrorOfDisplay`. Move to plist overrides and write `scale-resolutions` under `/Library/Displays/Contents/Resources/Overrides/DisplayVendorID-XXXX/DisplayProductID-XXXX`. Writing requires administrator approval through NSAppleScript and a reconnect. Remove the mirroring-based HiDPI state and methods, including enableHiDPIVirtual, disableHiDPIVirtual, and hiDPIMirrorMap.
- **Resolved** 2026-03-05
- **Lesson.** Use plist overrides for physical displays and CGVirtualDisplay for independent virtual outputs.

### ~~B-002: CGVirtualDisplay has no public header~~
- **Solution.** The user approved the private API. FreeDisplay-Bridging-Header.h declares CGVirtualDisplay and IOAVService. VirtualDisplayService implements virtual display creation and destruction.
- **Resolved** 2026-03-03

### ~~B-003: DDC brightness failed on some external displays~~
- **Solution.** IOFramebuffer I2C did not work on Apple Silicon. Add the ARM64 IOAVService DDC route through DCPAVServiceProxy and software dimming through the gamma table.
- **Resolved** 2026-03-03

### ~~B-001: Display names fell back to "Display N"~~
- **Historical solution.** Enumerate IODisplayConnect services with `IOServiceMatching("IODisplayConnect")` and `IODisplayCreateInfoDictionary`. Read a localized DisplayProductName after a vendor and product match, and label the built-in panel explicitly. Current code uses NSScreen for names.
- **Resolved** 2026-03-02
- **Lesson.** IOKit dictionary values may bridge as Int or UInt32.

### ~~B-000: Missing GENERATE_INFOPLIST_FILE prevented builds~~
- **Solution.** Set `GENERATE_INFOPLIST_FILE: YES` in project.yml.
- **Resolved** 2026-03-02
- **Lesson.** Enable Info.plist generation explicitly.

### ~~B-000b: DDCService singleton produced a Swift 6 concurrency error~~
- **Solution.** Mark the class `@unchecked Sendable` and set `SWIFT_STRICT_CONCURRENCY: minimal` in project.yml.
- **Resolved** 2026-03-02
- **Lesson.** A shared service needs an explicit concurrency strategy.
