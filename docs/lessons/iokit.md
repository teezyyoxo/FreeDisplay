# Lessons — IOKit

> Updated 2026-03-05.

## IOKit and DDC

- `DisplayVendorID` and `DisplayProductID` from `IODisplayCreateInfoDictionary` can bridge as Int. Try UInt32 and Int.
- Call `.takeRetainedValue()` on the `Unmanaged<CFDictionary>?` returned by `IODisplayCreateInfoDictionary`.
- `IOServiceGetMatchingServices` consumes the dictionary passed as its matching argument.
- Explicitly import `IOKit.i2c` for I2C and `IOKit.graphics` for IODisplay float parameter functions.
- `IOI2CRequest` is packed to four bytes. Its transaction-type fields use `IOOptionBits` (UInt32).
- Use `"brightness" as CFString` where Swift cannot import the `kIODisplayBrightnessKey` string macro.
- `withUnsafeMutableBytes` takes exclusive access to the array. Read through the raw buffer, for example `replyRaw.bindMemory(to: UInt8.self)`, or capture the count before the closure.
- Use `IOFBCopyI2CInterfaceForBus(framebuffer, busIndex, &interface)` to find a bus interface without walking the framebuffer's children.
- Mark methods that access main-actor DisplayInfo properties `@MainActor`. DDCService runs DDC I/O on ddcQueue.

## Screen rotation in phase 4

- Some SDKs reject `CGDisplayIOServicePort`. The historical fallback enumerated IODisplayConnect services and called `IORegistryEntryGetParentEntry(service, kIOServicePlane, &parent)` to locate the framebuffer. The vendor/model mapping was superseded by the identity rules below.
- The original rotation implementation set `IOFBTransform` with `IORegistryEntrySetCFProperty` and called `IOServiceRequestProbe(fb, 0x00000400)`. Index values 0, 1, 2, and 3 corresponded to 0°, 90°, 180°, and 270°.
- Import `IOKit.graphics` for the graphics constants used with `IOServiceRequestProbe`.

## Ambient light sensor in phase 11

- Find `AppleLMUController` with `IOServiceGetMatchingService` and connect with `IOServiceOpen`. The sensor call `IOConnectCallMethod(port, 0, nil, 0, nil, 0, &output, &outputCount, nil, &outputStructSize)` reads left and right UInt64 values.
- The `IOConnectCallMethod` structure-size argument maps size_t to Int in Swift. Pass zero or `&outputStructSize` as appropriate.
- Regenerate the Xcode project with `xcodegen generate` when other code cannot find a new source file's types.
- Annotate initializers that access other main-actor objects with `@MainActor` where isolation is required.

## Display matching in phases 13–15

### L-003: Vendor and model matching is unreliable
- **Symptom.** DisplayInfo showed "Display 2" and the DDC brightness slider had no effect.
- **Cause.** CoreGraphics vendor and model values differed from IOKit DisplayVendorID and DisplayProductID on the HKC H2435Q. The IODisplayConnect match failed.
- **Solution.** Get names from NSScreen.localizedName. The historical workaround looked up the service using CGDisplayIOServicePort.
- **Lesson.** Identifiers from different frameworks can differ for the same device.
- **Date** 2026-03-03

### L-004: Keep microsecond display lookups synchronous
- **Symptom.** Phase 14 made the DisplayInfo initializer's name lookup asynchronous. The UI briefly showed "Display N" and sometimes failed to replace it.
- **Cause.** Multiple refreshDisplays calls raced and superseded lookup results.
- **Solution.** Restore the synchronous name lookup.
- **Lesson.** Use async for material latency, such as operations over 100 ms. A microsecond lookup is simpler synchronously.
- **Date** 2026-03-03

## Apple Silicon DDC in phase 17

### L-005: IOFramebuffer I2C does not work on Apple Silicon
- **Symptom.** DDC brightness and contrast had no effect on external displays.
- **Cause.** Intel-era `IOFBCopyI2CInterfaceForBus` and `IOI2CSendRequest` returned without sending I2C data on Apple Silicon M1 through M4.
- **Solution.** Use `IOAVServiceCreateWithService`, `IOAVServiceWriteI2C`, and `IOAVServiceReadI2C`. Find external endpoints through DCPAVServiceProxy.
- **Lesson.** Display communication differs by architecture. MonitorControl and BetterDisplay use IOAVService on Apple Silicon. See [Journey to DDC on M1 Macs](https://alinpanaitiu.com/blog/journey-to-ddc-on-m1-macs/).
- **Date** 2026-03-03

### L-032: Never assign DDC endpoints by enumeration order
- **Incident (2026-11-05):** CG display 2 was G32QC A, but the first external AV proxy belonged to HP 27b Curved. Ancestor vendor/product lookup found no identity; sorted-index fallback swapped the ports. G32 commands changed HP while G32 stayed at 100%.
- **Identity location:** `DisplayAttributes.ProductAttributes` is on `IOMobileFramebufferShim` / `AppleCLCD2`. The AV endpoint's ancestor name explicitly identifies the framebuffer port (`dispext0:dcpav-service-epic:0`). Associate those port names, then require a unique name/serial match against main-actor display snapshots. Both connected panels reported the same numeric serial, so serial alone is insufficient.
- **Required fallback:** Missing/conflicting identity means no hardware route. Use GammaService for that display; never use array order, a remaining unmatched service, or vendor/model guesses. Duplicate panel identities must fail closed.
- **Lifecycle:** Configuration generations cancel old queued work; brightness callbacks check their display session. Reacquire and release AV connections per transaction, invalidate on wake/reconfiguration, and detect reused CG IDs. UUID persistence prevents software dimming moving to another physical panel.
- **Verification:** `bash tests/run-ddc-routing.sh` and `bash tests/run-brightness.sh`; live G32 100 → 70 readback with HP unchanged at 57, then restore. See [brightness routing](../brightness-routing.md).

### L-034: Verify maximum brightness with a monitor readback
- On December 1, 2026, FreeDisplay saved 100% for the HP 27b Curved while the panel reported 75/100 and the software dimming factor was neutral.
- An I2C send can succeed before the panel reaches the requested level. Read VCP brightness after requesting the ceiling and retry when the panel confirms a lower value. Use the reported native maximum and preserve behavior on monitors that accept writes without returning reads.
- Coalesced identical writes should complete the latest request. Its revision is the one BrightnessService accepts.
