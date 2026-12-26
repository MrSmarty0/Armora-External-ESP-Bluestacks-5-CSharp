# Armora — External BlueStacks 5 ESP (.NET Framework 4.7.2)

External read-only ESP overlay for **BlueStacks 5 (`HD-Player.exe`)** built on C# `.NET Framework 4.7.2` (`x64`), powered by [External-RPM-WPM-for-Bluestacks-5-Android-Emulator-CSharp](https://github.com/MrSmarty0/External-RPM-WPM-for-Bluestacks-5-Android-Emulator-CSharp).

## Features

- **Manual Connect / Disconnect** — attaches to `HD-Player.exe` PVM -> Android guest CR3 -> `libil2cpp.so` VMA on demand (no auto-attach on launch).
- **Zero-dependency GDI+ Layered Overlay** — click-through, topmost, synced to the BlueStacks render window.
- **Visuals** — Corner / Full / Filled Boxes, Snaplines (Top / Center / Bottom), Skeleton, Health Bar, Player Name, Distance, Weapon Name, Head Dot, HUD Counter.
- **Live Tuning & Colors** — Adjustable Max Distance, Box/Skeleton/Line thickness, Font Size, Box Fill Alpha, Overlay Delay, Knocked/Bot filters, and custom color pickers.

## Build & Run

```powershell
dotnet build Armora.sln -c Release -p:Platform=x64
```

Run `Armora\bin\x64\Release\net472\Armora.exe` as **Administrator** (`app.manifest` requests elevation).
