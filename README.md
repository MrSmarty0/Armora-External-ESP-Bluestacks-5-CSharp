<div align="center">

# Armora — External ESP for BlueStacks 5 (C# .NET 4.7.2)

**Zero-dependency, pure C# (`.NET Framework 4.7.2`, `x64`) external ESP overlay for BlueStacks 5 (`HD-Player.exe`), powered by [External-RPM-WPM-for-Bluestacks-5-Android-Emulator-CSharp](https://github.com/MrSmarty0/External-RPM-WPM-for-Bluestacks-5-Android-Emulator-CSharp).**

[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.7.2-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=flat-square&logo=windows&logoColor=white)](https://github.com/MrSmarty0/Armora-External-ESP-Bluestacks-5-CSharp)
[![Mode](https://img.shields.io/badge/Mode-External%20ESP%20Only-38bdf8?style=flat-square)](https://github.com/MrSmarty0/Armora-External-ESP-Bluestacks-5-CSharp)
[![License: MIT](https://img.shields.io/badge/License-MIT-2ea44f?style=flat-square)](LICENSE)

[Overview](#overview) • [Features](#features) • [Architecture](#architecture) • [Repository Layout](#repository-layout) • [Build & Run](#build--run) • [Credits](#credits)

</div>

---

## Overview

`Armora` is a standalone C# (`.NET Framework 4.7.2`, `x64`) external ESP application (`WinExe`) for **BlueStacks 5 (`HD-Player.exe`)**. It uses pure Win32 P/Invoke (`kernel32.dll` / `user32.dll` / `gdi32.dll`) with zero third-party NuGet dependencies.

It attaches externally to `HD-Player.exe` on demand (via **Connect / Disconnect**), resolves the Android guest `PVM` -> `CR3 (PGD)` -> `libil2cpp.so` VMA base, reads entity/bone/matrix data, and renders a click-through layered GDI+ overlay synced to the BlueStacks render window.

---

## Features

- **Manual Attach Control** — `Connect` and `Disconnect` buttons with package selector (`Auto Detect`, `Free Fire MAX`, `Free Fire (Normal)`, `Free Fire (India)`) and live telemetry (`InitBase`, `Match`, `Matrix`, `Entities`, `FPS`).
- **Visuals** — Master ESP, Boxes (`Corner` / `Full` / `Filled`), Snaplines (`Top` / `Center` / `Bottom`), Skeleton, Health Bar, Player Name, Distance (`m`), Weapon Name, Head Dot, and HUD Counter.
- **Live Tuning & Filters** — Adjustable Max Distance (`50–500m`), Box/Skeleton/Line thickness, Font Size, Box Fill Alpha, Overlay Refresh Delay, plus `Ignore Knocked` and `Ignore Bots` filters.
- **Custom Colors** — Live `ColorDialog` pickers for Enemy Box, Bot, Knocked, Skeleton, Snapline, and Text colors, with one-click `Reset All Defaults`.

---

## Architecture

```text
+-------------------------------------------------------------------------+
|  1. External BlueStacks 5 Bridge (ExternalMemory/* & InternalMemory.cs) |
|     HD-Player.exe -> PVM -> Android task_struct -> CR3 & libil2cpp.so   |
+------------------------------------+------------------------------------+
                                     |
                                     v
+-------------------------------------------------------------------------+
|  2. Read-Only Game State & Bone Reader (Core/Data.cs & Offsets.cs)     |
|     InitBase -> StaticClass -> CurrentMatch -> LocalPlayer -> Matrix    |
|     DictionaryEntities -> Health, Team, Name, Weapon, 3D Bone Transforms|
+------------------------------------+------------------------------------+
                                     |
                                     v
+-------------------------------------------------------------------------+
|  3. Layered Click-Through GDI+ Overlay & Tabbed UI (UI/*)               |
|     MainForm (Connect/Disconnect, Visuals, Tuning, Colors)              |
|     OverlayForm (UpdateLayeredWindow + W2S.WorldToScreen)               |
+-------------------------------------------------------------------------+
```

---

## Repository Layout

```text
Armora-External-ESP-Bluestacks-5-CSharp/
├── .gitignore
├── README.md
├── Armora.sln                           # Visual Studio 2022+ Solution (Debug|x64, Release|x64)
└── Armora/
    ├── Armora.csproj                    # .NET Framework 4.7.2 x64 WinExe + UAC manifest
    ├── app.manifest                     # requireAdministrator manifest
    ├── Program.cs                       # WinExe entry point
    ├── ExternalMemory/
    │   ├── Bluestacks.cs                # Task, CR3, VMA module resolution & RPM/WPM API
    │   ├── KernelStructs.cs             # Linux/Android guest struct offsets
    │   └── MemoryEngine.cs              # Win32 P/Invoke RPM/WPM & 4-level page-table walker
    ├── Core/
    │   ├── InternalMemory.cs            # Adapter routing Read/ReadArray/ReadString to BluestacksMemory
    │   ├── Adb.cs                       # Optional ADB fallback for libil2cpp.so base
    │   ├── Config.cs                    # Live ESP visuals, tuning, filters & colors
    │   ├── Core.cs                      # Shared camera matrix & entity dictionary
    │   ├── Data.cs                      # Read-only entity & bone reader loop
    │   ├── Offsets.cs                   # FF / FF MAX offsets & chain-validated InitBase detector
    │   ├── Transform.cs                 # Unity Transform hierarchy position solver
    │   ├── W2S.cs                       # 4x4 ViewMatrix World-to-Screen projection
    │   └── ...
    └── UI/
        ├── MainForm.cs                  # Frameless dark tabbed control UI
        └── OverlayForm.cs               # Transparent layered-window GDI+ ESP renderer
```

---

## Build & Run

### Prerequisites

- **OS:** Windows 10 / 11 (`x64`)
- **SDK:** `.NET SDK` with `.NET Framework 4.7.2` targeting pack (or Visual Studio 2022 / MSBuild)
- **Emulator:** BlueStacks 5 (`HD-Player.exe`) running with target app open
- **Privileges:** **Administrator** (`app.manifest` requests elevation)

### Commands

```powershell
git clone https://github.com/MrSmarty0/Armora-External-ESP-Bluestacks-5-CSharp.git
cd Armora-External-ESP-Bluestacks-5-CSharp

# Build Release x64
dotnet build Armora.sln -c Release -p:Platform=x64

# Run (Administrator)
.\Armora\bin\x64\Release\net472\Armora.exe
```

---

## Credits

- **External BlueStacks 5 RPM/WPM Bridge:** [External-RPM-WPM-for-Bluestacks-5-Android-Emulator-CSharp](https://github.com/MrSmarty0/External-RPM-WPM-for-Bluestacks-5-Android-Emulator-CSharp)
- **Maintained by:** [@MrSmarty0](https://github.com/MrSmarty0)
