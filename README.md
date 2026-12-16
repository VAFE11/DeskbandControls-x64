
# DeskbandControls

A Windows taskbar **Deskband plugin framework for foobar2000 controls and media widgets**, providing playback control, album art, playlist preview, and optional floating window mode.

Originally developed for classic Windows taskbar toolbars (Deskband API), DeskbandControls integrates tightly with foobar2000 and exposes a modular UI system for building taskbar-resident media widgets.

See this forum thread for more details: https://hydrogenaudio.org/index.php/topic,78234.0.html

---

## About this fork

This is a modified version of [Eldarien/DeskbandControls](https://github.com/Eldarien/DeskbandControls) 3.7.1, started in December 2026 to support **foobar2000 64-bit (x64)**. All credit for the original component goes to Eldarien. Like the original, it is distributed under the GNU GPL v3 (see [LICENSE](LICENSE)).

Changes made for the x64 port:

- foobar2000 SDK updated to the 2026-12-03 release
- x64 build configurations
- data sent by the plugin to the deskband keeps the same 32-bit layout in x64 builds
- default foobar2000 folder is now `%PROGRAMFILES%\foobar2000`
- x64 packaging script and complete removal script

Version 3.7.2 also updates Newtonsoft.Json to 13.0.4, which fixes [CVE-2024-21907](https://github.com/advisories/GHSA-5crp-9r3c-p9vr).

Version 3.7.3 adds:

- the mouse wheel and the tooltip no longer react when another window (for example a full-screen one) covers the controls
- new settings window with standard Windows controls; the settings file format is unchanged

**Status: working.** Tested by the maintainer with foobar2000 2.26.4 x64 on Windows 10 (build 19045): installation from scratch (3.7.1 x64 build) and update to 3.7.2. The changes of 3.7.3 were tried by the maintainer in test builds. Other configurations have not been tested.

### AI usage disclosure

The x64 port was 100% written with the help of an AI assistant (Claude Code, by Anthropic). See [AI_USAGE.md](AI_USAGE.md) for what was generated, how it was checked and what was not.

---

## Overview

DeskbandControls is a .NET-based Windows deskband application that hosts modular UI components for controlling and visualizing foobar2000 playback.

It provides:

- Taskbar-embedded media controls (play/pause/next/prev)
- Album art display
- Playlist context preview
- Optional peak meter visualization
- Floating window mode (alternative to taskbar docking)
- Configurable layout and module system

---

## Features

### Core functionality
- foobar2000 integration via plugin bridge (`dcmFoobar2000`)
- Real-time playback control (play, pause, stop, next, previous)
- Track metadata display (artist, title, etc.)
- Album art rendering (front cover or stub fallback)

### UI modules
- Album Art Module
- Playlist Preview Module
- Control Buttons Module
- Optional Peak Meter Module (depending on configuration)

### Display modes
- Windows taskbar Deskband mode
- Floating window mode
- Horizontal/compact layouts

### Configuration-driven
All layout and behavior is controlled via:

```
%APPDATA%\\DeskbandControls\\DeskbandControls.json
```

---

## Architecture

DeskbandControls is built using:

- **C# (.NET Framework 4.x WinForms)**
- Windows Shell Deskband API (COM-based integration)
- Dependency Injection via **Ninject**
- JSON configuration via **Newtonsoft.Json**
- foobar2000 plugin bridge (`dcmFoobar2000`)

### High-level design

```
Windows Explorer (Taskbar Host)
        ↓
Deskband COM Host (Explorer toolbar process)
        ↓
DeskbandControls .NET assembly
        ↓
Module system (UI widgets)
        ↓
dcmFoobar2000 bridge
        ↓
foobar2000 core
```

Modules are dynamically composed and rendered inside a single deskband container.

---

## Installation

1. Install foobar2000
2. Install DeskbandControls package
3. Register/select DeskbandControls in Windows taskbar toolbars:
   - Right click taskbar → Toolbars → DeskbandControls

### Complete removal

To remove every trace of the component, 32-bit or 64-bit (for example to test an installation from scratch):

1. Right click taskbar → Toolbars → untick Deskband Controls
2. Close foobar2000
3. Run `Output\clean_uninstall.cmd` as your normal user, it asks for elevation when needed

Run `Output\clean_uninstall.cmd -WhatIf` first to list what would be removed. Settings are moved to a backup folder in `%APPDATA%`; use `-KeepSettings` to leave them in place. For a portable foobar2000, add `-FoobarPath "D:\path\to\foobar2000"`.

---

## Configuration

Main configuration file:

```
%APPDATA%\\DeskbandControls\\DeskbandControls.json
```

---

## Windows 10 / Windows 11 Compatibility

### Windows 10
DeskbandControls generally works, but behavior depends on Explorer shell state:

- Taskbar toolbar support is partially restricted in newer builds
- Explorer restarts may be required after installation or configuration changes

### Windows 11
Windows 11 introduces significant limitations:

- Classic taskbar toolbar/deskband support is **removed**
- Deskband-based applications may not appear in the taskbar at all
- Floating window mode is often the only usable alternative

### Practical implications
- Deskband mode is legacy and not present on Windows 11
- Floating window mode is possible but requires a project redesign, specifically it can not be hosted as a COM deskband object any more.

---

## Known Issues

### Album art not showing
- Often caused by missing embedded front cover metadata
- Some files only contain generic or icon-based art
- Stub image is displayed as fallback

### UI not updating after button clicks
- Make sure foobar2000 is not running as administrator (can not control elevated process)

### Configuration corruption
- Deleting or resetting `DeskbandControls.json` resets UI state

---

## Troubleshooting

### Deskband not visible in taskbar
- Restart Explorer
- Ensure toolbar is enabled in taskbar context menu
- Re-register or reinstall component

### Controls work but UI does not refresh
- Restart Explorer process
- Check configuration JSON validity

### Album art stuck on stub image
- Verify foobar2000 metadata includes embedded artwork
- Check AlbumArt.Visible setting

### Settings not applying
- Ensure JSON file is writable
- Restart application / Explorer after changes

---

## FAQ

### Why is space in the taskbar wasted when peak meter is enabled?
The layout is fixed-width in deskband mode. Enabling/disabling modules does not always trigger automatic resizing.

### Can DeskbandControls be used on Windows 11?
Not reliably. Windows 11 removed or restricted classic deskband support. Floating window mode is the primary alternative.

### Does it work without foobar2000?
No. It is tightly coupled to foobar2000 via the dcmFoobar2000 bridge.


---

## Development

### Tech stack
- C# (.NET Framework 4.x)
- Windows Forms
- COM Deskband API
- Ninject (DI container)
- Newtonsoft.Json
- foobar2000 SDK bridge

### Solution structure (conceptual)

- Deskband (UI host)
- Deskband.Core (module system)
- dcmFoobar2000 (audio bridge)
- Modules (album art, playlist, controls)

---

## Build notes

- Requires .NET Framework 4.x
- Must be compiled for x86/x64 depending on Explorer host
- Registration required for COM deskband component
- foobar2000 plugin must match architecture

### Building the x64 component

Built with Visual Studio 2026 and these components: Desktop development with C++ (with ATL and C++/CLI support), .NET desktop development, .NET Framework 4.8 targeting pack.

From a Developer PowerShell, in the repository folder:

```
msbuild DeskbandControls.sln /restore /p:RestorePackagesConfig=true /p:Configuration=Release /p:Platform=x64
powershell -ExecutionPolicy Bypass -File Output\dev_package_plugin_x64.ps1
```

The package is created in `Output\bin\foo_deskband_controls_x64.fb2k-component`.

See Output directory for details.
