import AppKit
import CoreGraphics

class AppDelegate: NSObject, NSApplicationDelegate {
    func applicationDidFinishLaunching(_ notification: Notification) {
        // Debug has its own permission identity, but two instances must not control the displays.
        let bundleIDs = ["com.freedisplay.app", "com.freedisplay.app.debug"]
        let anotherInstanceIsRunning = NSWorkspace.shared.runningApplications.contains {
            !$0.isTerminated && $0.processIdentifier != ProcessInfo.processInfo.processIdentifier
                && bundleIDs.contains($0.bundleIdentifier ?? "")
        }
        if anotherInstanceIsRunning {
            print("[FreeDisplay] Another instance is already running, exiting.")
            NSApp.terminate(nil)
            return
        }

        BrightnessKeyService.shared.start()
    }

    func applicationWillTerminate(_ notification: Notification) {
        BrightnessKeyService.shared.stop()
        BrightnessHUDService.shared.stop()
        HDRBrightnessService.shared.stop()
        // GammaService restores each display's transfer table on termination.
        VirtualDisplayService.shared.destroyAll()
    }
}
