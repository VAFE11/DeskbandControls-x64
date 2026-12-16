# AI usage disclosure

This document describes how artificial intelligence was used in this fork of Deskband Controls.

Last updated: 2026-12-16

## Summary

| | |
|---|---|
| Tool | Claude Code (Anthropic) |
| Model | Claude Opus 5.5 |
| Scope | Port of the foobar2000 component from 32-bit to 64-bit (x64), then the changes of version 3.7.3 (mouse handling, settings window) |
| Original code (up to version 3.7.1) | Written by Eldarien, not part of this AI-assisted work |
| foobar2000 SDK | Official SDK by Peter Pawlowski, not AI-generated |
| AI features in the component | None. The component contains no AI and sends no data to any AI service |

## Who did what

**The maintainer of this fork (VAFE11)** started the project, provided the original source code and the SDK, set the scope (first only the changes needed for x64, then the changes of version 3.7.3), and is responsible for testing in foobar2000 and for publishing.

**The AI assistant** analysed the code, proposed the plan, wrote the changes listed below, ran the builds and drafted this document and the README additions.

## AI-written changes

| Files | Change |
|---|---|
| `DeskbandPlugin/deskband_actions.cpp` | Lengths, counts and indexes are sent as 32-bit integers and audio samples as 32-bit floats, as the deskband expects. One comparison adapted to the new SDK |
| `DeskbandPlugin.vcxproj`, `DeskbandBridge.vcxproj`, `DeskbandControls.sln` | x64 configurations, current toolset and Windows SDK, C++20 for the plugin |
| `foobar2000_sdk` (three `.vcxproj` files) | Toolset set to the installed Visual Studio default. SDK source code is unchanged |
| `dcmFoobar2000/Configuration/ConfigurationModel.cs` | Default foobar2000 folder |
| `dcmWeather/dcmWeather.csproj` | Reference to `DeskbandBridge` made independent of the platform |
| C# projects and their `packages.config` | Newtonsoft.Json updated from 12.0.3 to 13.0.4 (3.7.2) |
| `DeskbandBridge/DeskbandBridge.h`, `Output/!readme.txt` | Version number and changelog (3.7.2, 3.7.3) |
| `Deskband/App.cs`, `Deskband/UI/ModuleContainer.cs`, `Deskband/UI/TooltipProvider.cs`, `Deskband.Core/WinApi` | Mouse wheel and tooltip ignored when another window covers the controls (3.7.3) |
| `Deskband/Settings/SettingsForm.cs`, `SettingsPage.cs`, `SettingsEditors.cs` | New settings window. The code that builds the navigation tree is the original one (3.7.3) |
| `dcmFoobar2000/Configuration` | "Height" label spelling, folder selection for the foobar2000 path (3.7.3) |
| `nuget.config` | Package source used to restore dependencies |
| `Output/dev_package_plugin_x64.ps1` | New packaging script |
| `Output/clean_uninstall.ps1`, `Output/clean_uninstall.cmd` | New complete removal script |
| `README.md`, `AI_USAGE.md` | Documentation of this fork |

The exact changes can be reviewed in the git history, after the commit "Add README.md for DeskbandControls project" (`b6e6035`).

## Verification

Done by the AI assistant:

- the complete solution builds in Release x64
- the plugin also still builds in Release Win32
- the removal script was run in simulation mode (`-WhatIf`)
- for 3.7.2: two existing settings files were loaded and saved with the 3.7.1 and 3.7.2 libraries, with identical results, and deeply nested JSON is now rejected
- for 3.7.3: the settings window was run outside Explorer on a copy of existing settings. Browsing every page leaves the settings identical; editing, adding and removing texts, the mouse wheel and the Tab key were checked. The detection of a covering window was checked with test windows, not with the real taskbar

Done by the maintainer on 2026-12-16, with foobar2000 2.26.4 x64 on Windows 10 (build 19045). The first three points were done with the first x64 build (3.7.1):

- removal of the previous 32-bit era installation with the removal script
- installation from scratch with the x64 package
- use of the component in foobar2000, with no problem found
- update from 3.7.1 to 3.7.2, with no problem found
- for 3.7.3, with test builds: the controls no longer react to the mouse through other windows, and the settings window was reviewed

Not done:

- tests of the final 3.7.3 package (the test builds had the same code under other version numbers)
- saving and loading profiles from the new settings window
- tests of the settings window with a display scaling other than 100%
- installation of version 3.7.2 from scratch (only the update was tested)
- tests on other versions of Windows or foobar2000
- use of the Win32 build made with the new SDK (it was only compiled)
- an independent review of the code by a developer

AI-generated code can contain errors. Problems can be reported in the issues of this repository.

## License

This fork, including the AI-assisted changes, is distributed under the GNU GPL v3, like the original project.
