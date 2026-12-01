# Phase 19: Display presets

> Complete. Estimated complexity was medium.

## Goal

Expand one-click HiDPI into a general display preset system. Users can save the current display state and apply different configurations with a click.

## Tasks

### Task 1: Preset data model
- [x] Define the preset struct in `Models/DisplayPreset.swift`.
  - `id: UUID`, `name: String`, and `icon: String` (SF Symbol name)
  - `displays: [DisplayPresetEntry]`, with these fields in each entry:
    - `displayUUID: String` (matches the physical display)
    - `width: Int`, `height: Int`, and `isHiDPI: Bool` (target resolution)
    - `brightness: Double?` (optional brightness)
    - `arrangement: CGPoint?` (optional position)
    - `enableHiDPIVirtual: Bool` (whether to enable virtual HiDPI)
- [x] Create `Services/PresetService.swift` to load, save, and apply presets.
- [x] Store presets at `~/Library/Application Support/FreeDisplay/presets.json`.

**Implementation note.** Match displays through the existing stable `display.displayUUID`. Skip entries for offline displays when applying a preset.

### Task 2: Default presets
- [x] In HiDPI Mode, reuse the HiDPIPresetRow routine to enable virtual HiDPI, select 1920×1080, and arrange the displays.
- [x] In Native Mode, disable virtual HiDPI, restore the display's native resolution, and arrange the displays.
- [x] Protect presets marked `isBuiltin: true` from deletion.

**Implementation note.** Move HiDPIPresetRow's turnOn and turnOff logic into PresetService.applyPreset() and call the service from the row.

### Task 3: Save the current configuration as a preset
- [x] Add a Save as Preset button underneath the preset list in the menu.
- [x] Open an inline form with name and icon fields.
- [x] Capture the resolution, HiDPI status, brightness, and position of every current display.
- [x] Save the preset to presets.json.

**Implementation note.** Follow CreateVirtualDisplayForm for the inline form and use a Picker with predefined SF Symbols.

### Task 4: List and apply presets
- [x] Replace HiDPIPresetRow in MenuBarView with a preset section.
- [x] Show each preset's icon, name, and a green Current badge when it matches.
- [x] Apply a preset when clicked and show a loading spinner.
- [x] Allow long-press or right-click deletion for user-created presets.

**Implementation note.** The Current badge requires both the resolution and HiDPI state to match for every DisplayPresetEntry.

## Acceptance criteria

```bash
# Build successfully
xcodebuild -scheme FreeDisplay -configuration Debug build 2>&1 | tail -3

# Manual checks
# 1. Enable HiDPI, save a Work preset, turn HiDPI off, and apply Work. Verify HiDPI returns.
# 2. Select 1280×720, save a Low Resolution preset, and switch between the two presets.
# 3. Verify the default HiDPI Mode and Native Mode presets cannot be deleted.
```
